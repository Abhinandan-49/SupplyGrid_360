using SupplyGrid360.Domain.Enums;

namespace SupplyGrid360.Application.DTOs;

public sealed record PurchaseOrderLineDto(
    Guid Id,
    Guid ProductId,
    string SKU,
    string ProductName,
    int QuantityOrdered,
    decimal UnitCost);

public sealed record PurchaseOrderDto(
    Guid Id,
    string OrderNumber,
    Guid SupplierId,
    string SupplierName,
    Guid WarehouseId,
    string WarehouseCode,
    PurchaseOrderStatus Status,
    DateTime CreatedAtUtc,
    DateTime? ExpectedDeliveryUtc,
    DateTime? ReceivedAtUtc,
    IReadOnlyList<PurchaseOrderLineDto> Lines);

public sealed record CreatePurchaseOrderLineRequest(
    Guid ProductId,
    int QuantityOrdered,
    decimal UnitCost);

public sealed record CreatePurchaseOrderRequest(
    string? OrderNumber,
    Guid SupplierId,
    Guid WarehouseId,
    DateTime? ExpectedDeliveryUtc,
    IReadOnlyList<CreatePurchaseOrderLineRequest> Lines);

public sealed record UpdatePurchaseOrderStatusRequest(PurchaseOrderStatus Status);

public sealed record PurchaseOrderQuery(
    Guid? WarehouseId = null,
    Guid? SupplierId = null,
    PurchaseOrderStatus? Status = null,
    int Page = 1,
    int PageSize = 20);
