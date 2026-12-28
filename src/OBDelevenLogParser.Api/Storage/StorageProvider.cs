namespace OBDelevenLogParser.Api.Storage;

/// <summary>Selects which <see cref="ILogRepository"/> implementation the app runs with.</summary>
public enum StorageProvider
{
    /// <summary>Logs live in memory and are lost on restart (default, zero-config).</summary>
    InMemory,

    /// <summary>Logs are persisted to a SQLite file via <see cref="SqliteLogRepository"/>.</summary>
    Sqlite,
}
