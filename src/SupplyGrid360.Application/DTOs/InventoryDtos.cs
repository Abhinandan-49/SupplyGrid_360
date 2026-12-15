using SupplyGrid360.Domain.Enums;

namespace SupplyGrid360.Application.DTOs;

public sealed record StockLevelDto(
    Guid InventoryItemId,
    Guid WarehouseId,
    string WarehouseCode,
    Guid ProductId,
    string SKU,
    string ProductName,
    int QuantityOnHand,
    int ReservedQuantity,
    int AvailableQuantity,
    int ReorderThreshold,
    string RowVersion);

public sealed record StockLookupResult(
    StockLevelDto Stock,
    bool IsCacheHit);

public sealed record AdjustStockRequest(
    Guid WarehouseId,
    string SKU,
    StockTransactionType Type,
    int QuantityDelta,
    string ReferenceCode,
    string? Notes = null,
    string? RowVersion = null);

public sealed record StockTransactionDto(
    Guid Id,
    Guid InventoryItemId,
    string SKU,
    StockTransactionType Type,
    int QuantityDelta,
    string ReferenceCode,
    string Notes,
    DateTime CreatedAtUtc);

public sealed record TransactionQuery(
    string? SKU = null,
    StockTransactionType? Type = null,
    int Page = 1,
    int PageSize = 20);
