using System.Text.Json;
using StackExchange.Redis;
using ProductApi.Services;

namespace ProductApi.Services;

public class RedisCacheService : ICacheService
{
    private readonly IDatabase _database;
    private readonly IServer _server;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(IConnectionMultiplexer redis, ILogger<RedisCacheService> logger)
    {
        _database = redis.GetDatabase();
        _server = redis.GetServer(redis.GetEndPoints().First());
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        try
        {
            var value = await _database.StringGetAsync(key);
            if (value.IsNullOrEmpty)
            {
                _logger.LogInformation("❌ Cache miss for key: {Key}", key);
                return default;
            }

            _logger.LogInformation("✅ Cache hit for key: {Key}", key);
            return JsonSerializer.Deserialize<T>(value!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🚨 Error getting cache for key: {Key}", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
    {
        try
        {
            var json = JsonSerializer.Serialize(value);
            await _database.StringSetAsync(key, json, expiration);
            _logger.LogInformation("📝 Cache set for key: {Key} (expires in: {Expiration})", key, expiration?.ToString() ?? "none");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🚨 Error setting cache for key: {Key}", key);
        }
    }

    public async Task RemoveAsync(string key)
    {
        try
        {
            await _database.KeyDeleteAsync(key);
            _logger.LogInformation("🗑️ Cache removed for key: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🚨 Error removing cache for key: {Key}", key);
        }
    }

    public async Task RemoveByPrefixAsync(string prefix)
    {
        try
        {
            var keys = _server.Keys(pattern: $"{prefix}*").ToArray();
            if (keys.Length > 0)
            {
                await _database.KeyDeleteAsync(keys);
                _logger.LogInformation("🧹 Cache removed for prefix: {Prefix} ({Count} keys)", prefix, keys.Length);
            }
            else
            {
                _logger.LogInformation("ℹ️ No cache keys found for prefix: {Prefix}", prefix);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🚨 Error removing cache by prefix: {Prefix}", prefix);
        }
    }
}
