using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace SupplyGrid360.Backend.Services;

public interface IInventoryCacheService
{
    Task<(T? Value, bool IsHit)> GetAsync<T>(string key, CancellationToken ct = default);
    Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken ct = default);
    Task InvalidateInventoryAndWarehousesAsync(CancellationToken ct = default);
}

public sealed class RedisInventoryCacheService : IInventoryCacheService
{
    public const string InventoryCacheKey = "supplygrid:inventory:all";
    public const string WarehousesCacheKey = "supplygrid:warehouses:summary";

    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(5);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IDistributedCache _cache;
    private readonly ILogger<RedisInventoryCacheService> _logger;

    public RedisInventoryCacheService(
        IDistributedCache cache,
        ILogger<RedisInventoryCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<(T? Value, bool IsHit)> GetAsync<T>(string key, CancellationToken ct = default)
    {
        try
        {
            var raw = await _cache.GetStringAsync(key, ct);
            if (string.IsNullOrEmpty(raw))
            {
                return (default, false);
            }

            var value = JsonSerializer.Deserialize<T>(raw, JsonOptions);
            return value is not null ? (value, true) : (default, false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis GET failed for key {CacheKey}; falling back to source.", key);
            return (default, false);
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        try
        {
            var payload = JsonSerializer.Serialize(value, JsonOptions);
            await _cache.SetStringAsync(
                key,
                payload,
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl ?? DefaultTtl },
                ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis SET failed for key {CacheKey}.", key);
        }
    }

    public async Task InvalidateInventoryAndWarehousesAsync(CancellationToken ct = default)
    {
        try
        {
            await Task.WhenAll(
                _cache.RemoveAsync(InventoryCacheKey, ct),
                _cache.RemoveAsync(WarehousesCacheKey, ct));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache invalidation failed.");
        }
    }
}
