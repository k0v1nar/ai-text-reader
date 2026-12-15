namespace AIBookReader.Application.Abstractions;

public interface IDistributedLock
{
    Task<bool> TryAcquireAsync(string key, string owner, TimeSpan ttl, CancellationToken ct = default);
    Task ReleaseAsync(string key, string owner, CancellationToken ct = default);
}