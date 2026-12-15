using Microsoft.EntityFrameworkCore;
using SupplyGrid360.Application.Abstractions;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Domain.Entities;
using SupplyGrid360.Domain.Enums;
using SupplyGrid360.Domain.Exceptions;

namespace SupplyGrid360.Application.Services;

public interface IAlertService
{
    Task<PagedResult<ReorderAlertDto>> GetAlertsAsync(AlertQuery query, CancellationToken cancellationToken = default);
    Task<ReorderAlertDto> AcknowledgeAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class AlertService : IAlertService
{
    private readonly IAppDbContext _dbContext;

    public AlertService(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<ReorderAlertDto>> GetAlertsAsync(AlertQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var baseQuery = _dbContext.ReorderAlerts
            .AsNoTracking()
            .AsQueryable();

        if (query.WarehouseId.HasValue)
        {
            baseQuery = baseQuery.Where(a => a.WarehouseId == query.WarehouseId.Value);
        }

        if (query.Status.HasValue)
        {
            baseQuery = baseQuery.Where(a => a.Status == query.Status.Value);
        }
        else if (!query.IncludeResolved)
        {
            baseQuery = baseQuery.Where(a => a.Status != ReorderAlertStatus.Resolved);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var items = await baseQuery
            .OrderByDescending(a => a.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new ReorderAlertDto(
                a.Id,
                a.WarehouseId,
                a.Warehouse.Code,
                a.ProductId,
                a.Product.SKU,
                a.Product.Name,
                a.CurrentAvailableStock,
                a.Threshold,
                a.Status,
                a.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<ReorderAlertDto>(items, page, pageSize, totalCount);
    }

    public async Task<ReorderAlertDto> AcknowledgeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var alert = await _dbContext.ReorderAlerts
            .Include(a => a.Warehouse)
            .Include(a => a.Product)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(ReorderAlert), id);

        alert.Acknowledge();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ReorderAlertDto(
            alert.Id,
            alert.WarehouseId,
            alert.Warehouse.Code,
            alert.ProductId,
            alert.Product.SKU,
            alert.Product.Name,
            alert.CurrentAvailableStock,
            alert.Threshold,
            alert.Status,
            alert.CreatedAtUtc);
    }
}
