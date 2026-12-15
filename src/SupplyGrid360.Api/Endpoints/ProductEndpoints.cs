using Microsoft.AspNetCore.Http.HttpResults;
using SupplyGrid360.Api.Authorization;
using SupplyGrid360.Api.Filters;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Application.Services;

namespace SupplyGrid360.Api.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/products")
            .WithTags("Products")
            .RequireAuthorization(AuthorizationPolicies.ReadAccess);

        group.MapGet("/", GetProducts)
            .WithName("GetProducts")
            .WithSummary("List products with pagination and optional search/category filtering.")
            .Produces<PagedResult<ProductDto>>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}", GetProductById)
            .WithName("GetProductById")
            .WithSummary("Get a single product by ID.")
            .Produces<ProductDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateProduct)
            .RequireAuthorization(AuthorizationPolicies.OperationsAccess)
            .AddEndpointFilter<ValidationFilter<CreateProductRequest>>()
            .WithName("CreateProduct")
            .WithSummary("Create a new product SKU.")
            .Produces<ProductDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", UpdateProduct)
            .RequireAuthorization(AuthorizationPolicies.OperationsAccess)
            .AddEndpointFilter<ValidationFilter<UpdateProductRequest>>()
            .WithName("UpdateProduct")
            .WithSummary("Update an existing product.")
            .Produces<ProductDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:guid}", DeleteProduct)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("DeleteProduct")
            .WithSummary("Delete a product.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<PagedResult<ProductDto>>> GetProducts(
        IProductService productService,
        string? search = null,
        string? category = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await productService.GetPagedAsync(
            new ProductQuery(search, category, page, pageSize),
            cancellationToken);
        return TypedResults.Ok(result);
    }

    private static async Task<Ok<ProductDto>> GetProductById(
        Guid id,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var product = await productService.GetByIdAsync(id, cancellationToken);
        return TypedResults.Ok(product);
    }

    private static async Task<Created<ProductDto>> CreateProduct(
        CreateProductRequest request,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var created = await productService.CreateAsync(request, cancellationToken);
        return TypedResults.Created($"/api/v1/products/{created.Id}", created);
    }

    private static async Task<Ok<ProductDto>> UpdateProduct(
        Guid id,
        UpdateProductRequest request,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var updated = await productService.UpdateAsync(id, request, cancellationToken);
        return TypedResults.Ok(updated);
    }

    private static async Task<NoContent> DeleteProduct(
        Guid id,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        await productService.DeleteAsync(id, cancellationToken);
        return TypedResults.NoContent();
    }
}
