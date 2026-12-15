using Microsoft.EntityFrameworkCore;
using SupplyGrid360.Application.Abstractions;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Domain.Entities;
using SupplyGrid360.Domain.Exceptions;

namespace SupplyGrid360.Application.Services;

public interface IWarehouseService
{
    Task<PagedResult<WarehouseDto>> GetPagedAsync(WarehouseQuery query, CancellationToken cancellationToken = default);
    Task<WarehouseDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<WarehouseDto> CreateAsync(CreateWarehouseRequest request, CancellationToken cancellationToken = default);
    Task<WarehouseDto> UpdateAsync(Guid id, UpdateWarehouseRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class WarehouseService : IWarehouseService
{
    private readonly IAppDbContext _dbContext;

    public WarehouseService(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<WarehouseDto>> GetPagedAsync(WarehouseQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var baseQuery = _dbContext.Warehouses.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            baseQuery = baseQuery.Where(w =>
                w.Code.Contains(term) ||
                w.Name.Contains(term) ||
                w.Location.Contains(term));
        }

        if (query.IsActive.HasValue)
        {
            baseQuery = baseQuery.Where(w => w.IsActive == query.IsActive.Value);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var items = await baseQuery
            .OrderBy(w => w.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(w => new WarehouseDto(w.Id, w.Code, w.Name, w.Location, w.IsActive))
            .ToListAsync(cancellationToken);

        return new PagedResult<WarehouseDto>(items, page, pageSize, totalCount);
    }

    public async Task<WarehouseDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var warehouse = await _dbContext.Warehouses
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Warehouse), id);

        return MapToDto(warehouse);
    }

    public async Task<WarehouseDto> CreateAsync(CreateWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var exists = await _dbContext.Warehouses
            .AnyAsync(w => w.Code == normalizedCode, cancellationToken);

        if (exists)
        {
            throw new DuplicateEntityException($"Warehouse with code '{normalizedCode}' already exists.");
        }

        var warehouse = new Warehouse
        {
            Id = Guid.NewGuid(),
            Code = normalizedCode,
            Name = request.Name.Trim(),
            Location = request.Location.Trim(),
            IsActive = request.IsActive
        };

        _dbContext.Warehouses.Add(warehouse);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(warehouse);
    }

    public async Task<WarehouseDto> UpdateAsync(Guid id, UpdateWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        var warehouse = await _dbContext.Warehouses
            .FirstOrDefaultAsync(w => w.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Warehouse), id);

        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var duplicateCode = await _dbContext.Warehouses
            .AnyAsync(w => w.Id != id && w.Code == normalizedCode, cancellationToken);

        if (duplicateCode)
        {
            throw new DuplicateEntityException($"Warehouse with code '{normalizedCode}' already exists.");
        }

        warehouse.Code = normalizedCode;
        warehouse.Name = request.Name.Trim();
        warehouse.Location = request.Location.Trim();
        warehouse.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(warehouse);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var warehouse = await _dbContext.Warehouses
            .FirstOrDefaultAsync(w => w.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Warehouse), id);

        _dbContext.Warehouses.Remove(warehouse);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static WarehouseDto MapToDto(Warehouse w) =>
        new(w.Id, w.Code, w.Name, w.Location, w.IsActive);
}
