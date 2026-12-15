using StackExchange.Redis;

namespace AIBookReader.AiWorker.Redis;

public sealed class RedisDistributedLock
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisDistributedLock> _log;

    public RedisDistributedLock(IConnectionMultiplexer redis, ILogger<RedisDistributedLock> log)
    {
        _redis = redis;
        _log = log;
    }

    public async Task<bool> TryAcquireAsync(string key, string owner, TimeSpan ttl, CancellationToken ct = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            return await db.StringSetAsync(key, owner, ttl, When.NotExists);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Lock acquire failed for key {Key}", key);
            return false;
        }
    }

    public async Task ReleaseAsync(string key, string owner, CancellationToken ct = default)
    {
        // Атомарно: снять лок, только если владелец — мы
        const string script = @"
            if redis.call('get', KEYS[1]) == ARGV[1] then
                return redis.call('del', KEYS[1])
            else
                return 0
            end";
        try
        {
            var db = _redis.GetDatabase();
            await db.ScriptEvaluateAsync(script, new RedisKey[] { key }, new RedisValue[] { owner });
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Lock release failed for key {Key}", key);
        }
    }
}