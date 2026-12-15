namespace SupplyGrid360.Application.DTOs;

public sealed record ProductDto(
    Guid Id,
    string SKU,
    string Name,
    string Description,
    string Category,
    decimal UnitPrice,
    int ReorderThreshold,
    int ReorderQuantity);

public sealed record CreateProductRequest(
    string SKU,
    string Name,
    string Description,
    string Category,
    decimal UnitPrice,
    int ReorderThreshold,
    int ReorderQuantity);

public sealed record UpdateProductRequest(
    string SKU,
    string Name,
    string Description,
    string Category,
    decimal UnitPrice,
    int ReorderThreshold,
    int ReorderQuantity);

public sealed record ProductQuery(
    string? Search = null,
    string? Category = null,
    int Page = 1,
    int PageSize = 20);
