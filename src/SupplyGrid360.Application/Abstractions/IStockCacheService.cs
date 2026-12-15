using SupplyGrid360.Application.DTOs;

namespace SupplyGrid360.Application.Abstractions;

public interface IStockCacheService
{
    Task<StockLevelDto?> GetStockAsync(Guid warehouseId, string sku, CancellationToken cancellationToken = default);
    Task SetStockAsync(StockLevelDto stock, CancellationToken cancellationToken = default);
    Task InvalidateStockAsync(Guid warehouseId, string sku, CancellationToken cancellationToken = default);
}
