namespace SupplyGrid360.Backend.Models;

public sealed class InventoryItem
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string WarehouseId { get; set; } = string.Empty;
    public string WarehouseName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int ReorderThreshold { get; set; }
    public decimal UnitCost { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public string Status => CalculateStatus(Quantity, ReorderThreshold);

    public static string CalculateStatus(int quantity, int reorderThreshold)
    {
        if (quantity <= 0 || quantity <= Math.Max(1, reorderThreshold / 2))
        {
            return "Critical";
        }

        if (quantity <= reorderThreshold)
        {
            return "Low Stock";
        }

        return "In Stock";
    }
}

public sealed class WarehouseInfo
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public int CapacityUnits { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class StockMovement
{
    public Guid Id { get; set; }
    public Guid ItemId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string WarehouseId { get; set; } = string.Empty;
    public string WarehouseName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // "RESTOCK" | "DISPATCH"
    public int QuantityDelta { get; set; }
    public int PreviousQuantity { get; set; }
    public int NewQuantity { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string PerformedBy { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public sealed record InventoryItemDto(
    Guid Id,
    string Sku,
    string Name,
    string Category,
    string WarehouseId,
    string WarehouseName,
    int Quantity,
    int ReorderThreshold,
    decimal UnitCost,
    string Status,
    DateTime UpdatedAtUtc);

public sealed record WarehouseSummaryDto(
    string Id,
    string Code,
    string Name,
    string Region,
    int CapacityUnits,
    int TotalSkus,
    int TotalUnits,
    double UtilizationPercent,
    int LowStockAlerts,
    int CriticalAlerts,
    bool IsActive);

public sealed record DashboardKpiDto(
    int TotalSkus,
    int TotalStockUnits,
    int LowStockAlerts,
    int CriticalAlerts,
    int ActiveWarehouses,
    decimal TotalInventoryValue);

public sealed record InventoryResponseDto(
    IReadOnlyList<InventoryItemDto> Items,
    DashboardKpiDto Summary,
    int TotalCount);

public sealed record CreateInventoryItemRequest(
    string Sku,
    string Name,
    string Category,
    string WarehouseId,
    int Quantity,
    int ReorderThreshold,
    decimal UnitCost);

public sealed record AdjustStockRequest(
    string Type, // "RESTOCK" | "DISPATCH"
    int Quantity,
    string? Reason,
    string? PerformedBy);

public sealed record AdjustStockResponseDto(
    InventoryItemDto Item,
    StockMovement Movement);

public sealed class PurchaseOrderRecord
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public Guid ItemId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string WarehouseId { get; set; } = string.Empty;
    public string WarehouseName { get; set; } = string.Empty;
    public int QuantityOrdered { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost => QuantityOrdered * UnitCost;
    public string Status { get; set; } = "Draft"; // Draft | Submitted | Dispatched | Received | Cancelled
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ReceivedAtUtc { get; set; }
}

public sealed record CreatePurchaseOrderRequest(
    Guid ItemId,
    string SupplierName,
    int QuantityOrdered);

public sealed record UpdatePurchaseOrderStatusRequest(
    string Status);
