using SupplyGrid360.Domain.Enums;
using SupplyGrid360.Domain.Rules;

namespace SupplyGrid360.Domain.Entities;

public class PurchaseOrder
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid SupplierId { get; set; }
    public Guid WarehouseId { get; set; }
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ExpectedDeliveryUtc { get; set; }
    public DateTime? ReceivedAtUtc { get; set; }

    public Supplier Supplier { get; set; } = null!;
    public Warehouse Warehouse { get; set; } = null!;
    public ICollection<PurchaseOrderLine> Lines { get; set; } = new List<PurchaseOrderLine>();

    public void TransitionTo(PurchaseOrderStatus nextStatus, DateTime utcNow)
    {
        PurchaseOrderStateMachine.EnsureCanTransition(Status, nextStatus);
        Status = nextStatus;

        if (nextStatus == PurchaseOrderStatus.Received)
        {
            ReceivedAtUtc = utcNow;
        }
    }
}
