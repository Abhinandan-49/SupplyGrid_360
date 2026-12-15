using Microsoft.EntityFrameworkCore;
using SupplyGrid360.Application.Abstractions;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Domain.Entities;
using SupplyGrid360.Domain.Enums;
using SupplyGrid360.Domain.Exceptions;

namespace SupplyGrid360.Application.Services;

public interface IPurchaseOrderService
{
    Task<PagedResult<PurchaseOrderDto>> GetPagedAsync(PurchaseOrderQuery query, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> UpdateStatusAsync(Guid id, UpdatePurchaseOrderStatusRequest request, CancellationToken cancellationToken = default);
}

public sealed class PurchaseOrderService : IPurchaseOrderService
{
    private readonly IAppDbContext _dbContext;
    private readonly IStockCacheService _cacheService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public PurchaseOrderService(
        IAppDbContext dbContext,
        IStockCacheService cacheService,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _cacheService = cacheService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<PagedResult<PurchaseOrderDto>> GetPagedAsync(PurchaseOrderQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var baseQuery = _dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Supplier)
            .Include(po => po.Warehouse)
            .Include(po => po.Lines)
                .ThenInclude(l => l.Product)
            .AsQueryable();

        if (query.WarehouseId.HasValue)
        {
            baseQuery = baseQuery.Where(po => po.WarehouseId == query.WarehouseId.Value);
        }

        if (query.SupplierId.HasValue)
        {
            baseQuery = baseQuery.Where(po => po.SupplierId == query.SupplierId.Value);
        }

        if (query.Status.HasValue)
        {
            baseQuery = baseQuery.Where(po => po.Status == query.Status.Value);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var orders = await baseQuery
            .OrderByDescending(po => po.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PurchaseOrderDto>(
            orders.Select(MapToDto).ToList(),
            page,
            pageSize,
            totalCount);
    }

    public async Task<PurchaseOrderDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var po = await _dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(x => x.Supplier)
            .Include(x => x.Warehouse)
            .Include(x => x.Lines)
                .ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(PurchaseOrder), id);

        return MapToDto(po);
    }

    public async Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        var supplier = await _dbContext.Suppliers
            .FirstOrDefaultAsync(s => s.Id == request.SupplierId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Supplier), request.SupplierId);

        if (!supplier.IsActive)
        {
            throw new InvalidStateTransitionException($"Supplier '{supplier.Name}' is inactive and cannot receive purchase orders.");
        }

        var warehouse = await _dbContext.Warehouses
            .FirstOrDefaultAsync(w => w.Id == request.WarehouseId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Warehouse), request.WarehouseId);

        if (!warehouse.IsActive)
        {
            throw new InvalidStateTransitionException($"Warehouse '{warehouse.Code}' is inactive and cannot receive purchase orders.");
        }

        var productIds = request.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await _dbContext.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        foreach (var line in request.Lines)
        {
            if (!products.ContainsKey(line.ProductId))
            {
                throw new EntityNotFoundException(nameof(Product), line.ProductId);
            }
        }

        var now = _dateTimeProvider.UtcNow;
        var orderNumber = string.IsNullOrWhiteSpace(request.OrderNumber)
            ? $"PO-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
            : request.OrderNumber.Trim().ToUpperInvariant();

        var duplicateOrderNumber = await _dbContext.PurchaseOrders
            .AnyAsync(po => po.OrderNumber == orderNumber, cancellationToken);

        if (duplicateOrderNumber)
        {
            throw new DuplicateEntityException($"Purchase order '{orderNumber}' already exists.");
        }

        var poId = Guid.NewGuid();
        var purchaseOrder = new PurchaseOrder
        {
            Id = poId,
            OrderNumber = orderNumber,
            SupplierId = supplier.Id,
            WarehouseId = warehouse.Id,
            Status = PurchaseOrderStatus.Draft,
            CreatedAtUtc = now,
            ExpectedDeliveryUtc = request.ExpectedDeliveryUtc ?? now.AddDays(supplier.LeadTimeDays),
            Supplier = supplier,
            Warehouse = warehouse,
            Lines = request.Lines.Select(l => new PurchaseOrderLine
            {
                Id = Guid.NewGuid(),
                PurchaseOrderId = poId,
                ProductId = l.ProductId,
                QuantityOrdered = l.QuantityOrdered,
                UnitCost = l.UnitCost,
                Product = products[l.ProductId]
            }).ToList()
        };

        _dbContext.PurchaseOrders.Add(purchaseOrder);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(purchaseOrder);
    }

    public async Task<PurchaseOrderDto> UpdateStatusAsync(
        Guid id,
        UpdatePurchaseOrderStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var skusToInvalidate = new List<string>();
        Guid warehouseId = Guid.Empty;
        PurchaseOrderDto? updatedDto = null;

        await _dbContext.ExecuteInTransactionAsync(async ct =>
        {
            var po = await _dbContext.PurchaseOrders
                .Include(x => x.Supplier)
                .Include(x => x.Warehouse)
                .Include(x => x.Lines)
                    .ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new EntityNotFoundException(nameof(PurchaseOrder), id);

            var now = _dateTimeProvider.UtcNow;
            po.TransitionTo(request.Status, now);
            warehouseId = po.WarehouseId;

            if (request.Status == PurchaseOrderStatus.Received)
            {
                var productIds = po.Lines.Select(l => l.ProductId).Distinct().ToList();

                var existingItems = await _dbContext.InventoryItems
                    .Where(i => i.WarehouseId == po.WarehouseId && productIds.Contains(i.ProductId))
                    .ToDictionaryAsync(i => i.ProductId, ct);

                var activeAlerts = await _dbContext.ReorderAlerts
                    .Where(a =>
                        a.WarehouseId == po.WarehouseId &&
                        productIds.Contains(a.ProductId) &&
                        a.Status != ReorderAlertStatus.Resolved)
                    .ToListAsync(ct);

                foreach (var line in po.Lines)
                {
                    if (!existingItems.TryGetValue(line.ProductId, out var inventoryItem))
                    {
                        inventoryItem = new InventoryItem
                        {
                            Id = Guid.NewGuid(),
                            WarehouseId = po.WarehouseId,
                            ProductId = line.ProductId,
                            QuantityOnHand = 0,
                            ReservedQuantity = 0,
                            Warehouse = po.Warehouse,
                            Product = line.Product
                        };
                        _dbContext.InventoryItems.Add(inventoryItem);
                        existingItems[line.ProductId] = inventoryItem;
                    }

                    var signedDelta = inventoryItem.ApplyStockChange(
                        StockTransactionType.Inbound,
                        line.QuantityOrdered,
                        line.Product.SKU);

                    _dbContext.StockTransactions.Add(new StockTransaction
                    {
                        Id = Guid.NewGuid(),
                        InventoryItemId = inventoryItem.Id,
                        Type = StockTransactionType.Inbound,
                        QuantityDelta = signedDelta,
                        ReferenceCode = po.OrderNumber,
                        Notes = $"Received from Purchase Order {po.OrderNumber}",
                        CreatedAtUtc = now
                    });

                    foreach (var alert in activeAlerts.Where(a => a.ProductId == line.ProductId))
                    {
                        alert.Resolve();
                    }

                    skusToInvalidate.Add(line.Product.SKU);
                }
            }

            await _dbContext.SaveChangesAsync(ct);
            updatedDto = MapToDto(po);
        }, cancellationToken);

        foreach (var sku in skusToInvalidate.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            await _cacheService.InvalidateStockAsync(warehouseId, sku, cancellationToken);
        }

        return updatedDto!;
    }

    private static PurchaseOrderDto MapToDto(PurchaseOrder po) =>
        new(
            Id: po.Id,
            OrderNumber: po.OrderNumber,
            SupplierId: po.SupplierId,
            SupplierName: po.Supplier.Name,
            WarehouseId: po.WarehouseId,
            WarehouseCode: po.Warehouse.Code,
            Status: po.Status,
            CreatedAtUtc: po.CreatedAtUtc,
            ExpectedDeliveryUtc: po.ExpectedDeliveryUtc,
            ReceivedAtUtc: po.ReceivedAtUtc,
            Lines: po.Lines
                .Select(l => new PurchaseOrderLineDto(
                    l.Id,
                    l.ProductId,
                    l.Product.SKU,
                    l.Product.Name,
                    l.QuantityOrdered,
                    l.UnitCost))
                .ToList());
}
