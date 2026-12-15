using SupplyGrid360.Domain.Enums;
using SupplyGrid360.Domain.Exceptions;

namespace SupplyGrid360.Domain.Entities;

public class ReorderAlert
{
    public Guid Id { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public int CurrentAvailableStock { get; set; }
    public int Threshold { get; set; }
    public ReorderAlertStatus Status { get; set; } = ReorderAlertStatus.Open;
    public DateTime CreatedAtUtc { get; set; }

    public Warehouse Warehouse { get; set; } = null!;
    public Product Product { get; set; } = null!;

    public void Acknowledge()
    {
        if (Status == ReorderAlertStatus.Resolved)
        {
            throw new InvalidStateTransitionException("Cannot acknowledge an already resolved alert.");
        }
        Status = ReorderAlertStatus.Acknowledged;
    }

    public void Resolve()
    {
        Status = ReorderAlertStatus.Resolved;
    }
}
