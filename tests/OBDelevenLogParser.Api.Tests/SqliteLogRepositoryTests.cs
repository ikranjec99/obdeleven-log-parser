using OBDelevenLogParser.Api.Storage;
using OBDelevenLogParser.Core.Parsing;

namespace OBDelevenLogParser.Api.Tests;

/// <summary>
/// Verifies the durable storage path end to end against a real SQLite file,
/// including that data survives a fresh repository instance (i.e. an app restart).
/// </summary>
public sealed class SqliteLogRepositoryTests : IDisposable
{
    private readonly string _path;

    public SqliteLogRepositoryTests()
    {
        _path = Path.Combine(Path.GetTempPath(), $"obdlog-{Guid.NewGuid():N}.db");
    }

    private static Core.Models.OBDLog ParseSample() =>
        OBDParser.Parse(TestLogFixture.ValidLog
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    [Fact]
    public async Task Add_Get_RoundTripsTheTypedLog()
    {
        var repo = new SqliteLogRepository(_path);

        var stored = await repo.AddAsync("sample.txt", ParseSample());
        var loaded = await repo.GetAsync(stored.Id);

        Assert.NotNull(loaded);
        Assert.Equal("Volkswagen Golf 7R", loaded!.Log.Vehicle.Car);
        Assert.Equal(2018, loaded.Log.Vehicle.Year);
        Assert.Equal("P008700", loaded.Log.Modules[0].Faults[0].Code);
    }

    [Fact]
    public async Task Data_SurvivesANewRepositoryInstance()
    {
        string id;
        {
            var repo = new SqliteLogRepository(_path);
            id = (await repo.AddAsync("sample.txt", ParseSample())).Id;
        }

        var reopened = new SqliteLogRepository(_path);
        var loaded = await reopened.GetAsync(id);

        Assert.NotNull(loaded);
        Assert.Equal("Volkswagen Golf 7R", loaded!.Log.Vehicle.Car);
    }

    [Fact]
    public async Task GetAll_ReturnsNewestFirst()
    {
        var repo = new SqliteLogRepository(_path);

        var first = await repo.AddAsync("first.txt", ParseSample());
        await Task.Delay(20);
        var second = await repo.AddAsync("second.txt", ParseSample());

        var all = await repo.GetAllAsync();
        Assert.Equal(second.Id, all[0].Id);
        Assert.Equal(first.Id, all[1].Id);
    }

    [Fact]
    public async Task Remove_DeletesTheRow()
    {
        var repo = new SqliteLogRepository(_path);
        var stored = await repo.AddAsync("sample.txt", ParseSample());

        Assert.True(await repo.RemoveAsync(stored.Id));
        Assert.Null(await repo.GetAsync(stored.Id));
        Assert.False(await repo.RemoveAsync(stored.Id));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        // Delete only THIS test's files (never a glob: other test classes run in
        // parallel and their obdlog-*.db files would be caught by a wildcard).
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            try { File.Delete(_path + suffix); } catch (IOException) { /* best effort */ }
        }
    }
}
