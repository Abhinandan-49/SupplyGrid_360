using Microsoft.AspNetCore.Http.HttpResults;
using SupplyGrid360.Api.Authorization;
using SupplyGrid360.Api.Filters;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Application.Services;
using SupplyGrid360.Domain.Enums;

namespace SupplyGrid360.Api.Endpoints;

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/inventory")
            .WithTags("Inventory")
            .RequireAuthorization(AuthorizationPolicies.ReadAccess);

        group.MapGet("/{warehouseId:guid}/{sku}", GetStock)
            .WithName("GetStockByWarehouseAndSku")
            .WithSummary("Lookup warehouse stock level for a SKU using Redis cache-aside (sets X-Cache: HIT|MISS).")
            .Produces<StockLevelDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/adjust", AdjustStock)
            .RequireAuthorization(AuthorizationPolicies.OperationsAccess)
            .AddEndpointFilter<ValidationFilter<AdjustStockRequest>>()
            .WithName("AdjustStock")
            .WithSummary("Apply an Inbound, Outbound, Adjustment, or Reservation mutation with optimistic concurrency and cache invalidation.")
            .Produces<StockLevelDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{warehouseId:guid}/transactions", GetTransactions)
            .WithName("GetWarehouseStockTransactions")
            .WithSummary("Get paginated stock movement audit log for a warehouse.")
            .Produces<PagedResult<StockTransactionDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<StockLevelDto>> GetStock(
        Guid warehouseId,
        string sku,
        IInventoryService inventoryService,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await inventoryService.GetStockAsync(warehouseId, sku, cancellationToken);
        httpContext.Response.Headers["X-Cache"] = result.IsCacheHit ? "HIT" : "MISS";
        return TypedResults.Ok(result.Stock);
    }

    private static async Task<Ok<StockLevelDto>> AdjustStock(
        AdjustStockRequest request,
        IInventoryService inventoryService,
        CancellationToken cancellationToken)
    {
        var updated = await inventoryService.AdjustStockAsync(request, cancellationToken);
        return TypedResults.Ok(updated);
    }

    private static async Task<Ok<PagedResult<StockTransactionDto>>> GetTransactions(
        Guid warehouseId,
        IInventoryService inventoryService,
        string? sku = null,
        StockTransactionType? type = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await inventoryService.GetTransactionsAsync(
            warehouseId,
            new TransactionQuery(sku, type, page, pageSize),
            cancellationToken);
        return TypedResults.Ok(result);
    }
}
