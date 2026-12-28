using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OBDelevenLogParser.Api.Tests;

/// <summary>
/// Verifies the storage-provider wiring in <see cref="Program"/>: when
/// <c>Storage__Provider=Sqlite</c> is configured (e.g. the env var set in Docker),
/// the API must use the durable repository and data must survive an app restart.
/// </summary>
public sealed class SqliteStorageIntegrationTests : IDisposable
{
    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"obdlog-e2e-{Guid.NewGuid():N}.db");

    private WebApplicationFactory<Program> CreateApp()
    {
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting("Storage:Provider", "Sqlite")
                                              .UseSetting("Storage:SqlitePath", _dbPath));
        return factory;
    }

    [Fact]
    public async Task SqliteProvider_EndToEnd_LogSurvivesAppRestart()
    {
        // First "run": upload a log through the real HTTP stack.
        string id;
        using (var app = CreateApp())
        {
            var client = app.CreateClient();

            var form = new MultipartFormDataContent();
            form.Add(new StringContent(TestLogFixture.ValidLog, Encoding.UTF8, "text/plain"),
                     "file", "OBDeleven_Log.txt");
            var upload = await client.PostAsync("/api/logs", form);
            upload.EnsureSuccessStatusCode();

            var stored = await upload.Content.ReadFromJsonAsync<StoredSummary>();
            Assert.NotNull(stored);
            Assert.False(string.IsNullOrWhiteSpace(stored.Id));
            Assert.True(File.Exists(_dbPath), "SQLite file should exist while the app runs.");
            id = stored.Id!;
        }

        // "Restart": a brand-new app instance pointed at the same database file.
        using (var restarted = CreateApp())
        {
            var client = restarted.CreateClient();

            var list = await client.GetFromJsonAsync<List<StoredSummary>>("/api/logs");
            Assert.NotNull(list);
            Assert.Contains(list, s => s.Id == id);

            var detail = await client.GetAsync($"/api/logs/{id}");
            Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        }
    }

    [Fact]
    public async Task DefaultProvider_IsInMemory_NoSqliteFileCreated()
    {
        using var app = new WebApplicationFactory<Program>();
        var client = app.CreateClient();

        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(File.Exists(_dbPath));
    }

    private sealed record StoredSummary(string? Id, string? Car, int? Year);

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        // Delete only THIS test's files (never a glob: other test classes run in
        // parallel and their obdlog-*.db files would be caught by a wildcard).
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            try { File.Delete(_dbPath + suffix); } catch (IOException) { /* best effort */ }
        }
    }
}
