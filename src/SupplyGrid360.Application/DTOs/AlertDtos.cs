using SupplyGrid360.Domain.Enums;

namespace SupplyGrid360.Application.DTOs;

public sealed record ReorderAlertDto(
    Guid Id,
    Guid WarehouseId,
    string WarehouseCode,
    Guid ProductId,
    string SKU,
    string ProductName,
    int CurrentAvailableStock,
    int Threshold,
    ReorderAlertStatus Status,
    DateTime CreatedAtUtc);

public sealed record AlertQuery(
    Guid? WarehouseId = null,
    ReorderAlertStatus? Status = null,
    bool IncludeResolved = false,
    int Page = 1,
    int PageSize = 20);
