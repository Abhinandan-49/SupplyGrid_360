using Microsoft.EntityFrameworkCore;
using SupplyGrid360.Application.Abstractions;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Domain.Entities;
using SupplyGrid360.Domain.Enums;
using SupplyGrid360.Domain.Exceptions;

namespace SupplyGrid360.Application.Services;

public interface IInventoryService
{
    Task<StockLookupResult> GetStockAsync(Guid warehouseId, string sku, CancellationToken cancellationToken = default);
    Task<StockLevelDto> AdjustStockAsync(AdjustStockRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<StockTransactionDto>> GetTransactionsAsync(Guid warehouseId, TransactionQuery query, CancellationToken cancellationToken = default);
}

public sealed class InventoryService : IInventoryService
{
    private readonly IAppDbContext _dbContext;
    private readonly IStockCacheService _cacheService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public InventoryService(
        IAppDbContext dbContext,
        IStockCacheService cacheService,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _cacheService = cacheService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<StockLookupResult> GetStockAsync(Guid warehouseId, string sku, CancellationToken cancellationToken = default)
    {
        var normalizedSku = sku.Trim().ToUpperInvariant();

        var cached = await _cacheService.GetStockAsync(warehouseId, normalizedSku, cancellationToken);
        if (cached is not null)
        {
            return new StockLookupResult(cached, IsCacheHit: true);
        }

        var item = await _dbContext.InventoryItems
            .AsNoTracking()
            .Include(i => i.Warehouse)
            .Include(i => i.Product)
            .FirstOrDefaultAsync(
                i => i.WarehouseId == warehouseId && i.Product.SKU == normalizedSku,
                cancellationToken)
            ?? throw new EntityNotFoundException(nameof(InventoryItem), $"{warehouseId}/{normalizedSku}");

        var dto = MapToDto(item);
        await _cacheService.SetStockAsync(dto, cancellationToken);

        return new StockLookupResult(dto, IsCacheHit: false);
    }

    public async Task<StockLevelDto> AdjustStockAsync(AdjustStockRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedSku = request.SKU.Trim().ToUpperInvariant();
        StockLevelDto? resultDto = null;

        await _dbContext.ExecuteInTransactionAsync(async ct =>
        {
            var item = await _dbContext.InventoryItems
                .Include(i => i.Warehouse)
                .Include(i => i.Product)
                .FirstOrDefaultAsync(
                    i => i.WarehouseId == request.WarehouseId && i.Product.SKU == normalizedSku,
                    ct);

            if (item is null)
            {
                var warehouse = await _dbContext.Warehouses
                    .FirstOrDefaultAsync(w => w.Id == request.WarehouseId, ct)
                    ?? throw new EntityNotFoundException(nameof(Warehouse), request.WarehouseId);

                var product = await _dbContext.Products
                    .FirstOrDefaultAsync(p => p.SKU == normalizedSku, ct)
                    ?? throw new EntityNotFoundException(nameof(Product), normalizedSku);

                if (request.Type is not (StockTransactionType.Inbound or StockTransactionType.Adjustment) ||
                    request.QuantityDelta <= 0)
                {
                    throw new InsufficientStockException(0, Math.Abs(request.QuantityDelta), normalizedSku);
                }

                item = new InventoryItem
                {
                    Id = Guid.NewGuid(),
                    WarehouseId = warehouse.Id,
                    ProductId = product.Id,
                    QuantityOnHand = 0,
                    ReservedQuantity = 0,
                    Warehouse = warehouse,
                    Product = product
                };

                _dbContext.InventoryItems.Add(item);
            }
            else if (!string.IsNullOrWhiteSpace(request.RowVersion))
            {
                var expectedRowVersion = Convert.FromBase64String(request.RowVersion);
                _dbContext.Entry(item).Property(x => x.RowVersion).OriginalValue = expectedRowVersion;
            }

            var signedDelta = item.ApplyStockChange(request.Type, request.QuantityDelta, normalizedSku);

            var transaction = new StockTransaction
            {
                Id = Guid.NewGuid(),
                InventoryItemId = item.Id,
                Type = request.Type,
                QuantityDelta = signedDelta,
                ReferenceCode = request.ReferenceCode.Trim(),
                Notes = request.Notes?.Trim() ?? string.Empty,
                CreatedAtUtc = _dateTimeProvider.UtcNow
            };

            _dbContext.StockTransactions.Add(transaction);

            if (item.AvailableQuantity > item.Product.ReorderThreshold)
            {
                var activeAlerts = await _dbContext.ReorderAlerts
                    .Where(a =>
                        a.WarehouseId == item.WarehouseId &&
                        a.ProductId == item.ProductId &&
                        a.Status != ReorderAlertStatus.Resolved)
                    .ToListAsync(ct);

                foreach (var alert in activeAlerts)
                {
                    alert.Resolve();
                }
            }

            await _dbContext.SaveChangesAsync(ct);
            resultDto = MapToDto(item);
        }, cancellationToken);

        await _cacheService.InvalidateStockAsync(request.WarehouseId, normalizedSku, cancellationToken);

        return resultDto!;
    }

    public async Task<PagedResult<StockTransactionDto>> GetTransactionsAsync(
        Guid warehouseId,
        TransactionQuery query,
        CancellationToken cancellationToken = default)
    {
        var warehouseExists = await _dbContext.Warehouses
            .AsNoTracking()
            .AnyAsync(w => w.Id == warehouseId, cancellationToken);

        if (!warehouseExists)
        {
            throw new EntityNotFoundException(nameof(Warehouse), warehouseId);
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var baseQuery = _dbContext.StockTransactions
            .AsNoTracking()
            .Where(t => t.InventoryItem.WarehouseId == warehouseId);

        if (!string.IsNullOrWhiteSpace(query.SKU))
        {
            var normalizedSku = query.SKU.Trim().ToUpperInvariant();
            baseQuery = baseQuery.Where(t => t.InventoryItem.Product.SKU == normalizedSku);
        }

        if (query.Type.HasValue)
        {
            baseQuery = baseQuery.Where(t => t.Type == query.Type.Value);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var items = await baseQuery
            .OrderByDescending(t => t.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new StockTransactionDto(
                t.Id,
                t.InventoryItemId,
                t.InventoryItem.Product.SKU,
                t.Type,
                t.QuantityDelta,
                t.ReferenceCode,
                t.Notes,
                t.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<StockTransactionDto>(items, page, pageSize, totalCount);
    }

    private static StockLevelDto MapToDto(InventoryItem item) =>
        new(
            InventoryItemId: item.Id,
            WarehouseId: item.WarehouseId,
            WarehouseCode: item.Warehouse.Code,
            ProductId: item.ProductId,
            SKU: item.Product.SKU,
            ProductName: item.Product.Name,
            QuantityOnHand: item.QuantityOnHand,
            ReservedQuantity: item.ReservedQuantity,
            AvailableQuantity: item.AvailableQuantity,
            ReorderThreshold: item.Product.ReorderThreshold,
            RowVersion: Convert.ToBase64String(item.RowVersion));
}
