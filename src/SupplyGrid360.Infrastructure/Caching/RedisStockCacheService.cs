using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SupplyGrid360.Application.Abstractions;
using SupplyGrid360.Application.DTOs;

namespace SupplyGrid360.Infrastructure.Caching;

public sealed class RedisStockCacheService : IStockCacheService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IDistributedCache _cache;
    private readonly ILogger<RedisStockCacheService> _logger;

    public RedisStockCacheService(IDistributedCache cache, ILogger<RedisStockCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public static string BuildCacheKey(Guid warehouseId, string sku) =>
        $"stock:{warehouseId}:{sku.Trim().ToUpperInvariant()}";

    public async Task<StockLevelDto?> GetStockAsync(
        Guid warehouseId,
        string sku,
        CancellationToken cancellationToken = default)
    {
        var key = BuildCacheKey(warehouseId, sku);

        try
        {
            var payload = await _cache.GetStringAsync(key, cancellationToken);
            if (string.IsNullOrEmpty(payload))
            {
                return null;
            }

            return JsonSerializer.Deserialize<StockLevelDto>(payload, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache read failed for key {CacheKey}. Falling back to database.", key);
            return null;
        }
    }

    public async Task SetStockAsync(StockLevelDto stock, CancellationToken cancellationToken = default)
    {
        var key = BuildCacheKey(stock.WarehouseId, stock.SKU);

        try
        {
            var payload = JsonSerializer.Serialize(stock, JsonOptions);
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = CacheTtl
            };

            await _cache.SetStringAsync(key, payload, options, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache write failed for key {CacheKey}.", key);
        }
    }

    public async Task InvalidateStockAsync(
        Guid warehouseId,
        string sku,
        CancellationToken cancellationToken = default)
    {
        var key = BuildCacheKey(warehouseId, sku);

        try
        {
            await _cache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache invalidation failed for key {CacheKey}.", key);
        }
    }
}
