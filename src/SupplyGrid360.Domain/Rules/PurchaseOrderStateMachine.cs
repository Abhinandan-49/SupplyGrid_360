using SupplyGrid360.Domain.Enums;
using SupplyGrid360.Domain.Exceptions;

namespace SupplyGrid360.Domain.Rules;

/// <summary>
/// Enforces valid Purchase Order lifecycle transitions:
/// Draft -&gt; Submitted -&gt; Dispatched -&gt; Received, or Cancelled from any state prior to Received.
/// </summary>
public static class PurchaseOrderStateMachine
{
    private static readonly IReadOnlyDictionary<PurchaseOrderStatus, PurchaseOrderStatus[]> AllowedTransitions =
        new Dictionary<PurchaseOrderStatus, PurchaseOrderStatus[]>
        {
            [PurchaseOrderStatus.Draft] = [PurchaseOrderStatus.Submitted, PurchaseOrderStatus.Cancelled],
            [PurchaseOrderStatus.Submitted] = [PurchaseOrderStatus.Dispatched, PurchaseOrderStatus.Cancelled],
            [PurchaseOrderStatus.Dispatched] = [PurchaseOrderStatus.Received, PurchaseOrderStatus.Cancelled],
            [PurchaseOrderStatus.Received] = [],
            [PurchaseOrderStatus.Cancelled] = []
        };

    public static bool CanTransition(PurchaseOrderStatus current, PurchaseOrderStatus next)
    {
        return AllowedTransitions.TryGetValue(current, out var allowed) && allowed.Contains(next);
    }

    public static void EnsureCanTransition(PurchaseOrderStatus current, PurchaseOrderStatus next)
    {
        if (!CanTransition(current, next))
        {
            throw new InvalidStateTransitionException(
                $"Cannot transition PurchaseOrder from '{current}' to '{next}'.");
        }
    }

    public static IReadOnlyCollection<PurchaseOrderStatus> GetAllowedNextStatuses(PurchaseOrderStatus current)
    {
        return AllowedTransitions.TryGetValue(current, out var allowed)
            ? allowed
            : Array.Empty<PurchaseOrderStatus>();
    }
}
