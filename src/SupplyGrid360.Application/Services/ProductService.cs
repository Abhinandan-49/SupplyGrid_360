using Microsoft.EntityFrameworkCore;
using SupplyGrid360.Application.Abstractions;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Domain.Entities;
using SupplyGrid360.Domain.Exceptions;

namespace SupplyGrid360.Application.Services;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetPagedAsync(ProductQuery query, CancellationToken cancellationToken = default);
    Task<ProductDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<ProductDto> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class ProductService : IProductService
{
    private readonly IAppDbContext _dbContext;

    public ProductService(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<ProductDto>> GetPagedAsync(ProductQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var baseQuery = _dbContext.Products.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            baseQuery = baseQuery.Where(p =>
                p.SKU.Contains(term) ||
                p.Name.Contains(term) ||
                p.Description.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var category = query.Category.Trim();
            baseQuery = baseQuery.Where(p => p.Category == category);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var items = await baseQuery
            .OrderBy(p => p.SKU)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductDto(
                p.Id,
                p.SKU,
                p.Name,
                p.Description,
                p.Category,
                p.UnitPrice,
                p.ReorderThreshold,
                p.ReorderQuantity))
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductDto>(items, page, pageSize, totalCount);
    }

    public async Task<ProductDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Product), id);

        return MapToDto(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedSku = request.SKU.Trim().ToUpperInvariant();

        var exists = await _dbContext.Products
            .AnyAsync(p => p.SKU == normalizedSku, cancellationToken);

        if (exists)
        {
            throw new DuplicateEntityException($"Product with SKU '{normalizedSku}' already exists.");
        }

        var product = new Product
        {
            Id = Guid.NewGuid(),
            SKU = normalizedSku,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            Category = request.Category.Trim(),
            UnitPrice = request.UnitPrice,
            ReorderThreshold = request.ReorderThreshold,
            ReorderQuantity = request.ReorderQuantity
        };

        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(product);
    }

    public async Task<ProductDto> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Product), id);

        var normalizedSku = request.SKU.Trim().ToUpperInvariant();

        var duplicateSku = await _dbContext.Products
            .AnyAsync(p => p.Id != id && p.SKU == normalizedSku, cancellationToken);

        if (duplicateSku)
        {
            throw new DuplicateEntityException($"Product with SKU '{normalizedSku}' already exists.");
        }

        product.SKU = normalizedSku;
        product.Name = request.Name.Trim();
        product.Description = request.Description?.Trim() ?? string.Empty;
        product.Category = request.Category.Trim();
        product.UnitPrice = request.UnitPrice;
        product.ReorderThreshold = request.ReorderThreshold;
        product.ReorderQuantity = request.ReorderQuantity;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(product);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Product), id);

        _dbContext.Products.Remove(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static ProductDto MapToDto(Product p) =>
        new(p.Id, p.SKU, p.Name, p.Description, p.Category, p.UnitPrice, p.ReorderThreshold, p.ReorderQuantity);
}
