using OBDelevenLogParser.Core.Models;

namespace OBDelevenLogParser.Api.Storage;

/// <summary>
/// Persistence boundary for parsed logs. The app runs on
/// <see cref="InMemoryLogRepository"/> by default and on <see cref="SqliteLogRepository"/>
/// when <c>Storage:Provider</c> is set to <c>Sqlite</c>. Methods are async so no
/// request thread is ever blocked on storage IO.
/// </summary>
public interface ILogRepository
{
    Task<StoredLog> AddAsync(string fileName, OBDLog log);

    /// <summary>Newest uploads first.</summary>
    Task<IReadOnlyList<StoredLog>> GetAllAsync();

    Task<StoredLog?> GetAsync(string id);

    Task<bool> RemoveAsync(string id);
}
