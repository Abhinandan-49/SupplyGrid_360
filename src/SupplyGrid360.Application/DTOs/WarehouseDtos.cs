namespace SupplyGrid360.Application.DTOs;

public sealed record WarehouseDto(
    Guid Id,
    string Code,
    string Name,
    string Location,
    bool IsActive);

public sealed record CreateWarehouseRequest(
    string Code,
    string Name,
    string Location,
    bool IsActive = true);

public sealed record UpdateWarehouseRequest(
    string Code,
    string Name,
    string Location,
    bool IsActive);

public sealed record WarehouseQuery(
    string? Search = null,
    bool? IsActive = null,
    int Page = 1,
    int PageSize = 20);
