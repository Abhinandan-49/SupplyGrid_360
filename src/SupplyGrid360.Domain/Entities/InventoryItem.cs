using SupplyGrid360.Domain.Enums;
using SupplyGrid360.Domain.Exceptions;

namespace SupplyGrid360.Domain.Entities;

public class InventoryItem
{
    public Guid Id { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public int QuantityOnHand { get; set; }
    public int ReservedQuantity { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public Warehouse Warehouse { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public ICollection<StockTransaction> StockTransactions { get; set; } = new List<StockTransaction>();

    public int AvailableQuantity => QuantityOnHand - ReservedQuantity;

    /// <summary>
    /// Applies a validated stock mutation and returns the signed quantity delta recorded in the ledger.
    /// </summary>
    public int ApplyStockChange(StockTransactionType type, int quantityDelta, string? sku = null)
    {
        if (quantityDelta == 0)
        {
            throw new InvalidOperationException("Quantity delta must be non-zero.");
        }

        switch (type)
        {
            case StockTransactionType.Inbound:
                if (quantityDelta <= 0)
                {
                    throw new InvalidOperationException("Inbound quantity must be positive.");
                }
                QuantityOnHand += quantityDelta;
                return quantityDelta;

            case StockTransactionType.Outbound:
                var outboundQty = Math.Abs(quantityDelta);
                if (AvailableQuantity < outboundQty)
                {
                    throw new InsufficientStockException(AvailableQuantity, outboundQty, sku);
                }
                QuantityOnHand -= outboundQty;
                return -outboundQty;

            case StockTransactionType.Adjustment:
                var newOnHand = QuantityOnHand + quantityDelta;
                if (newOnHand < ReservedQuantity)
                {
                    throw new InsufficientStockException(AvailableQuantity, Math.Abs(quantityDelta), sku);
                }
                if (newOnHand < 0)
                {
                    throw new InsufficientStockException(QuantityOnHand, Math.Abs(quantityDelta), sku);
                }
                QuantityOnHand = newOnHand;
                return quantityDelta;

            case StockTransactionType.Reservation:
                if (quantityDelta > 0)
                {
                    if (AvailableQuantity < quantityDelta)
                    {
                        throw new InsufficientStockException(AvailableQuantity, quantityDelta, sku);
                    }
                    ReservedQuantity += quantityDelta;
                    return quantityDelta;
                }
                var releaseQty = Math.Abs(quantityDelta);
                if (ReservedQuantity < releaseQty)
                {
                    throw new InsufficientStockException(ReservedQuantity, releaseQty, sku);
                }
                ReservedQuantity -= releaseQty;
                return quantityDelta;

            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported stock transaction type.");
        }
    }
}
