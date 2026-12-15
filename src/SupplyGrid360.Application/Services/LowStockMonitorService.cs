using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SupplyGrid360.Application.Abstractions;
using SupplyGrid360.Domain.Entities;
using SupplyGrid360.Domain.Enums;

namespace SupplyGrid360.Application.Services;

public interface ILowStockMonitorService
{
    Task<int> ScanAndCreateAlertsAsync(CancellationToken cancellationToken = default);
}

public sealed class LowStockMonitorService : ILowStockMonitorService
{
    private readonly IAppDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<LowStockMonitorService> _logger;

    public LowStockMonitorService(
        IAppDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        ILogger<LowStockMonitorService> logger)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<int> ScanAndCreateAlertsAsync(CancellationToken cancellationToken = default)
    {
        var lowStockItems = await _dbContext.InventoryItems
            .AsNoTracking()
            .Include(i => i.Warehouse)
            .Include(i => i.Product)
            .Where(i =>
                i.Warehouse.IsActive &&
                (i.QuantityOnHand - i.ReservedQuantity) <= i.Product.ReorderThreshold)
            .ToListAsync(cancellationToken);

        if (lowStockItems.Count == 0)
        {
            return 0;
        }

        var existingOpenKeys = await _dbContext.ReorderAlerts
            .AsNoTracking()
            .Where(a => a.Status == ReorderAlertStatus.Open || a.Status == ReorderAlertStatus.Acknowledged)
            .Select(a => new { a.WarehouseId, a.ProductId })
            .ToListAsync(cancellationToken);

        var openKeySet = existingOpenKeys
            .Select(k => (k.WarehouseId, k.ProductId))
            .ToHashSet();

        var now = _dateTimeProvider.UtcNow;
        var createdCount = 0;

        foreach (var item in lowStockItems)
        {
            if (openKeySet.Contains((item.WarehouseId, item.ProductId)))
            {
                continue;
            }

            var available = item.QuantityOnHand - item.ReservedQuantity;
            var alert = new ReorderAlert
            {
                Id = Guid.NewGuid(),
                WarehouseId = item.WarehouseId,
                ProductId = item.ProductId,
                CurrentAvailableStock = available,
                Threshold = item.Product.ReorderThreshold,
                Status = ReorderAlertStatus.Open,
                CreatedAtUtc = now
            };

            _dbContext.ReorderAlerts.Add(alert);
            openKeySet.Add((item.WarehouseId, item.ProductId));
            createdCount++;

            _logger.LogWarning(
                "Low stock alert created for Warehouse {WarehouseCode} ({WarehouseId}), SKU {SKU} ({ProductId}): Available={AvailableStock}, Threshold={Threshold}, RecommendedReorderQty={ReorderQuantity}",
                item.Warehouse.Code,
                item.WarehouseId,
                item.Product.SKU,
                item.ProductId,
                available,
                item.Product.ReorderThreshold,
                item.Product.ReorderQuantity);
        }

        if (createdCount > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return createdCount;
    }
}
