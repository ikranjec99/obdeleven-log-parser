using System.Collections.Concurrent;
using OBDelevenLogParser.Core.Models;

namespace OBDelevenLogParser.Api.Storage;

public sealed class InMemoryLogRepository : ILogRepository
{
    private readonly ConcurrentDictionary<string, StoredLog> _logs = new();

    public Task<StoredLog> AddAsync(string fileName, OBDLog log)
    {
        var stored = new StoredLog(
            Id: Guid.NewGuid().ToString("N"),
            FileName: fileName,
            UploadedUtc: DateTime.UtcNow,
            Log: log);

        _logs[stored.Id] = stored;
        return Task.FromResult(stored);
    }

    public Task<IReadOnlyList<StoredLog>> GetAllAsync() =>
        Task.FromResult<IReadOnlyList<StoredLog>>(
            _logs.Values
                .OrderByDescending(l => l.UploadedUtc)
                .ToList());

    public Task<StoredLog?> GetAsync(string id) =>
        Task.FromResult(_logs.GetValueOrDefault(id));

    public Task<bool> RemoveAsync(string id) =>
        Task.FromResult(_logs.TryRemove(id, out _));
}
