using Microsoft.AspNetCore.Http.HttpResults;
using SupplyGrid360.Api.Authorization;
using SupplyGrid360.Api.Filters;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Application.Services;

namespace SupplyGrid360.Api.Endpoints;

public static class WarehouseEndpoints
{
    public static IEndpointRouteBuilder MapWarehouseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/warehouses")
            .WithTags("Warehouses")
            .RequireAuthorization(AuthorizationPolicies.ReadAccess);

        group.MapGet("/", GetWarehouses)
            .WithName("GetWarehouses")
            .WithSummary("List warehouses with pagination and optional search/status filtering.")
            .Produces<PagedResult<WarehouseDto>>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}", GetWarehouseById)
            .WithName("GetWarehouseById")
            .WithSummary("Get a single warehouse by ID.")
            .Produces<WarehouseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateWarehouse)
            .RequireAuthorization(AuthorizationPolicies.OperationsAccess)
            .AddEndpointFilter<ValidationFilter<CreateWarehouseRequest>>()
            .WithName("CreateWarehouse")
            .WithSummary("Create a new warehouse.")
            .Produces<WarehouseDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", UpdateWarehouse)
            .RequireAuthorization(AuthorizationPolicies.OperationsAccess)
            .AddEndpointFilter<ValidationFilter<UpdateWarehouseRequest>>()
            .WithName("UpdateWarehouse")
            .WithSummary("Update an existing warehouse.")
            .Produces<WarehouseDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:guid}", DeleteWarehouse)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("DeleteWarehouse")
            .WithSummary("Delete a warehouse.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<PagedResult<WarehouseDto>>> GetWarehouses(
        IWarehouseService warehouseService,
        string? search = null,
        bool? isActive = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await warehouseService.GetPagedAsync(
            new WarehouseQuery(search, isActive, page, pageSize),
            cancellationToken);
        return TypedResults.Ok(result);
    }

    private static async Task<Ok<WarehouseDto>> GetWarehouseById(
        Guid id,
        IWarehouseService warehouseService,
        CancellationToken cancellationToken)
    {
        var warehouse = await warehouseService.GetByIdAsync(id, cancellationToken);
        return TypedResults.Ok(warehouse);
    }

    private static async Task<Created<WarehouseDto>> CreateWarehouse(
        CreateWarehouseRequest request,
        IWarehouseService warehouseService,
        CancellationToken cancellationToken)
    {
        var created = await warehouseService.CreateAsync(request, cancellationToken);
        return TypedResults.Created($"/api/v1/warehouses/{created.Id}", created);
    }

    private static async Task<Ok<WarehouseDto>> UpdateWarehouse(
        Guid id,
        UpdateWarehouseRequest request,
        IWarehouseService warehouseService,
        CancellationToken cancellationToken)
    {
        var updated = await warehouseService.UpdateAsync(id, request, cancellationToken);
        return TypedResults.Ok(updated);
    }

    private static async Task<NoContent> DeleteWarehouse(
        Guid id,
        IWarehouseService warehouseService,
        CancellationToken cancellationToken)
    {
        await warehouseService.DeleteAsync(id, cancellationToken);
        return TypedResults.NoContent();
    }
}
