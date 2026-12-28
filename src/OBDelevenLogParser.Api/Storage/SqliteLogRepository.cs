using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;
using OBDelevenLogParser.Core.Models;

namespace OBDelevenLogParser.Api.Storage;

/// <summary>
/// Durable <see cref="ILogRepository"/> backed by a SQLite file. The parsed
/// <see cref="OBDLog"/> is stored as a JSON document alongside queryable metadata
/// columns, which keeps the schema stable as the model evolves without forcing a
/// normalization of the whole graph.
/// </summary>
public sealed class SqliteLogRepository : ILogRepository
{
    private const string Schema = """
        CREATE TABLE IF NOT EXISTS logs (
            id            TEXT PRIMARY KEY,
            file_name     TEXT NOT NULL,
            uploaded_utc  TEXT NOT NULL,
            log_json      TEXT NOT NULL,
            car           TEXT NOT NULL DEFAULT '',
            fault_count   INTEGER NOT NULL DEFAULT 0,
            module_count  INTEGER NOT NULL DEFAULT 0
        );
        CREATE INDEX IF NOT EXISTS ix_logs_uploaded_utc ON logs (uploaded_utc DESC);
        """;

    private readonly string _connectionString;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public SqliteLogRepository(string databasePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = true,
        };
        _connectionString = builder.ToString();

        using var connection = Open();
        connection.Execute(Schema);
        // WAL lets readers run concurrently with a single writer.
        connection.Execute("PRAGMA journal_mode = WAL;");
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        // Generous busy timeout so concurrent requests queue rather than fail.
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA busy_timeout = 5000;";
        command.ExecuteNonQuery();
        return connection;
    }

    public async Task<StoredLog> AddAsync(string fileName, OBDLog log)
    {
        var stored = new StoredLog(
            Id: Guid.NewGuid().ToString("N"),
            FileName: fileName,
            UploadedUtc: DateTime.UtcNow,
            Log: log);

        const string sql = """
            INSERT INTO logs (id, file_name, uploaded_utc, log_json, car, fault_count, module_count)
            VALUES (@Id, @FileName, @UploadedUtc, @LogJson, @Car, @FaultCount, @ModuleCount);
            """;

        await _writeLock.WaitAsync();
        try
        {
            await using var connection = Open();
            await connection.ExecuteAsync(sql, new
            {
                stored.Id,
                stored.FileName,
                UploadedUtc = stored.UploadedUtc.ToString("O"),
                LogJson = JsonSerializer.Serialize(stored.Log, _json),
                Car = stored.Log.Vehicle.Car,
                FaultCount = stored.Log.Modules.Sum(m => m.Faults.Count),
                ModuleCount = stored.Log.Modules.Count,
            });
        }
        finally
        {
            _writeLock.Release();
        }

        return stored;
    }

    public async Task<IReadOnlyList<StoredLog>> GetAllAsync()
    {
        const string sql = "SELECT id, file_name, uploaded_utc, log_json FROM logs ORDER BY uploaded_utc DESC;";

        await using var connection = Open();
        var rows = await connection.QueryAsync<LogRow>(sql);
        return rows.Select(Materialize).ToList();
    }

    public async Task<StoredLog?> GetAsync(string id)
    {
        const string sql = "SELECT id, file_name, uploaded_utc, log_json FROM logs WHERE id = @Id;";

        await using var connection = Open();
        var row = await connection.QueryFirstOrDefaultAsync<LogRow>(sql, new { Id = id });
        return row is null ? null : Materialize(row);
    }

    public async Task<bool> RemoveAsync(string id)
    {
        const string sql = "DELETE FROM logs WHERE id = @Id;";

        await _writeLock.WaitAsync();
        try
        {
            await using var connection = Open();
            var affected = await connection.ExecuteAsync(sql, new { Id = id });
            return affected > 0;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private StoredLog Materialize(LogRow row) => new(
        Id: row.id,
        FileName: row.file_name,
        UploadedUtc: DateTime.Parse(row.uploaded_utc, null, System.Globalization.DateTimeStyles.RoundtripKind),
        Log: JsonSerializer.Deserialize<OBDLog>(row.log_json, _json)
            ?? throw new InvalidOperationException($"Stored log '{row.id}' has no deserializable payload."));

    private sealed class LogRow
    {
        public string id { get; set; } = "";
        public string file_name { get; set; } = "";
        public string uploaded_utc { get; set; } = "";
        public string log_json { get; set; } = "";
    }
}
