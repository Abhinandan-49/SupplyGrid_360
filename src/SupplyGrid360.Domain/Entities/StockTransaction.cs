using SupplyGrid360.Domain.Enums;

namespace SupplyGrid360.Domain.Entities;

public class StockTransaction
{
    public Guid Id { get; set; }
    public Guid InventoryItemId { get; set; }
    public StockTransactionType Type { get; set; }
    public int QuantityDelta { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }

    public InventoryItem InventoryItem { get; set; } = null!;
}
