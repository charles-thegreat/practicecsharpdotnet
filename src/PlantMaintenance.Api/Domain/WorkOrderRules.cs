namespace PlantMaintenance.Api.Domain;

public static class WorkOrderRules
{
    public static readonly WorkOrderStatus[] OpenStatuses =
        [WorkOrderStatus.Open, WorkOrderStatus.InProgress, WorkOrderStatus.OnHold];

    private static readonly Dictionary<WorkOrderStatus, WorkOrderStatus[]> Transitions = new()
    {
        [WorkOrderStatus.Open] = [WorkOrderStatus.InProgress, WorkOrderStatus.OnHold, WorkOrderStatus.Cancelled],
        [WorkOrderStatus.InProgress] = [WorkOrderStatus.OnHold, WorkOrderStatus.Completed],
        [WorkOrderStatus.OnHold] = [WorkOrderStatus.InProgress, WorkOrderStatus.Cancelled],
        [WorkOrderStatus.Completed] = [],
        [WorkOrderStatus.Cancelled] = [],
    };

    public static IReadOnlyDictionary<WorkOrderStatus, WorkOrderStatus[]> AllowedTransitions => Transitions;

    public static bool IsOpen(WorkOrderStatus status) => OpenStatuses.Contains(status);

    /// <summary>Returns null if the change is allowed, otherwise a message explaining why not.</summary>
    public static string? CheckTransition(WorkOrderStatus from, WorkOrderStatus to, int? technicianId)
    {
        if (!Transitions[from].Contains(to))
        {
            return $"A work order that is {from} can't be moved to {to}.";
        }

        if (to == WorkOrderStatus.InProgress && technicianId is null)
        {
            return "Assign a technician before starting work.";
        }

        return null;
    }
}
