using Microsoft.AspNetCore.Http.HttpResults;
using SupplyGrid360.Api.Authorization;
using SupplyGrid360.Api.Filters;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Application.Services;

namespace SupplyGrid360.Api.Endpoints;

public static class SupplierEndpoints
{
    public static IEndpointRouteBuilder MapSupplierEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/suppliers")
            .WithTags("Suppliers")
            .RequireAuthorization(AuthorizationPolicies.ReadAccess);

        group.MapGet("/", GetSuppliers)
            .WithName("GetSuppliers")
            .WithSummary("List suppliers.")
            .Produces<IReadOnlyList<SupplierDto>>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}", GetSupplierById)
            .WithName("GetSupplierById")
            .WithSummary("Get supplier by ID.")
            .Produces<SupplierDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateSupplier)
            .RequireAuthorization(AuthorizationPolicies.OperationsAccess)
            .AddEndpointFilter<ValidationFilter<CreateSupplierRequest>>()
            .WithName("CreateSupplier")
            .WithSummary("Create a new supplier.")
            .Produces<SupplierDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        return app;
    }

    private static async Task<Ok<IReadOnlyList<SupplierDto>>> GetSuppliers(
        ISupplierService supplierService,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var suppliers = await supplierService.GetAllAsync(isActive, cancellationToken);
        return TypedResults.Ok(suppliers);
    }

    private static async Task<Ok<SupplierDto>> GetSupplierById(
        Guid id,
        ISupplierService supplierService,
        CancellationToken cancellationToken)
    {
        var supplier = await supplierService.GetByIdAsync(id, cancellationToken);
        return TypedResults.Ok(supplier);
    }

    private static async Task<Created<SupplierDto>> CreateSupplier(
        CreateSupplierRequest request,
        ISupplierService supplierService,
        CancellationToken cancellationToken)
    {
        var created = await supplierService.CreateAsync(request, cancellationToken);
        return TypedResults.Created($"/api/v1/suppliers/{created.Id}", created);
    }
}
