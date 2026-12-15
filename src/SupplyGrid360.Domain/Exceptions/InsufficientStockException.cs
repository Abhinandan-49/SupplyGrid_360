namespace SupplyGrid360.Domain.Exceptions;

public sealed class InsufficientStockException : DomainException
{
    public int AvailableQuantity { get; }
    public int RequestedQuantity { get; }

    public InsufficientStockException(int availableQuantity, int requestedQuantity, string? sku = null)
        : base(
            sku is null
                ? $"Insufficient available stock. Available: {availableQuantity}, Requested: {requestedQuantity}."
                : $"Insufficient available stock for SKU '{sku}'. Available: {availableQuantity}, Requested: {requestedQuantity}.",
            "insufficient_stock")
    {
        AvailableQuantity = availableQuantity;
        RequestedQuantity = requestedQuantity;
    }
}
