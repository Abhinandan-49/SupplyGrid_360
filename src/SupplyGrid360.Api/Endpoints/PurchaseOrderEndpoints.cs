using Microsoft.AspNetCore.Http.HttpResults;
using SupplyGrid360.Api.Authorization;
using SupplyGrid360.Api.Filters;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Application.Services;
using SupplyGrid360.Domain.Enums;

namespace SupplyGrid360.Api.Endpoints;

public static class PurchaseOrderEndpoints
{
    public static IEndpointRouteBuilder MapPurchaseOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/purchase-orders")
            .WithTags("Purchase Orders")
            .RequireAuthorization(AuthorizationPolicies.ReadAccess);

        group.MapGet("/", GetPurchaseOrders)
            .WithName("GetPurchaseOrders")
            .WithSummary("List purchase orders with pagination and optional filters.")
            .Produces<PagedResult<PurchaseOrderDto>>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}", GetPurchaseOrderById)
            .WithName("GetPurchaseOrderById")
            .WithSummary("Get purchase order details by ID.")
            .Produces<PurchaseOrderDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreatePurchaseOrder)
            .RequireAuthorization(AuthorizationPolicies.OperationsAccess)
            .AddEndpointFilter<ValidationFilter<CreatePurchaseOrderRequest>>()
            .WithName("CreatePurchaseOrder")
            .WithSummary("Create a new Draft purchase order with line items.")
            .Produces<PurchaseOrderDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id:guid}/status", UpdatePurchaseOrderStatus)
            .RequireAuthorization(AuthorizationPolicies.OperationsAccess)
            .AddEndpointFilter<ValidationFilter<UpdatePurchaseOrderStatusRequest>>()
            .WithName("UpdatePurchaseOrderStatus")
            .WithSummary("Transition a purchase order status (Draft -> Submitted -> Dispatched -> Received, or Cancelled).")
            .Produces<PurchaseOrderDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<Ok<PagedResult<PurchaseOrderDto>>> GetPurchaseOrders(
        IPurchaseOrderService purchaseOrderService,
        Guid? warehouseId = null,
        Guid? supplierId = null,
        PurchaseOrderStatus? status = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await purchaseOrderService.GetPagedAsync(
            new PurchaseOrderQuery(warehouseId, supplierId, status, page, pageSize),
            cancellationToken);
        return TypedResults.Ok(result);
    }

    private static async Task<Ok<PurchaseOrderDto>> GetPurchaseOrderById(
        Guid id,
        IPurchaseOrderService purchaseOrderService,
        CancellationToken cancellationToken)
    {
        var po = await purchaseOrderService.GetByIdAsync(id, cancellationToken);
        return TypedResults.Ok(po);
    }

    private static async Task<Created<PurchaseOrderDto>> CreatePurchaseOrder(
        CreatePurchaseOrderRequest request,
        IPurchaseOrderService purchaseOrderService,
        CancellationToken cancellationToken)
    {
        var created = await purchaseOrderService.CreateAsync(request, cancellationToken);
        return TypedResults.Created($"/api/v1/purchase-orders/{created.Id}", created);
    }

    private static async Task<Ok<PurchaseOrderDto>> UpdatePurchaseOrderStatus(
        Guid id,
        UpdatePurchaseOrderStatusRequest request,
        IPurchaseOrderService purchaseOrderService,
        CancellationToken cancellationToken)
    {
        var updated = await purchaseOrderService.UpdateStatusAsync(id, request, cancellationToken);
        return TypedResults.Ok(updated);
    }
}
