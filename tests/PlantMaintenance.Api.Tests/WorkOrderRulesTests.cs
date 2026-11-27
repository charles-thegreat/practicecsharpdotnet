using PlantMaintenance.Api.Domain;

namespace PlantMaintenance.Api.Tests;

public class WorkOrderRulesTests
{
    private const int TechnicianId = 7;

    [Theory]
    [InlineData(WorkOrderStatus.Open, WorkOrderStatus.InProgress)]
    [InlineData(WorkOrderStatus.Open, WorkOrderStatus.OnHold)]
    [InlineData(WorkOrderStatus.Open, WorkOrderStatus.Cancelled)]
    [InlineData(WorkOrderStatus.InProgress, WorkOrderStatus.OnHold)]
    [InlineData(WorkOrderStatus.InProgress, WorkOrderStatus.Completed)]
    [InlineData(WorkOrderStatus.OnHold, WorkOrderStatus.InProgress)]
    [InlineData(WorkOrderStatus.OnHold, WorkOrderStatus.Cancelled)]
    public void Allows_normal_workflow(WorkOrderStatus from, WorkOrderStatus to)
    {
        Assert.Null(WorkOrderRules.CheckTransition(from, to, TechnicianId));
    }

    [Theory]
    [InlineData(WorkOrderStatus.Open, WorkOrderStatus.Completed)]
    [InlineData(WorkOrderStatus.InProgress, WorkOrderStatus.Open)]
    [InlineData(WorkOrderStatus.OnHold, WorkOrderStatus.Completed)]
    [InlineData(WorkOrderStatus.Completed, WorkOrderStatus.InProgress)]
    [InlineData(WorkOrderStatus.Cancelled, WorkOrderStatus.Open)]
    public void Rejects_changes_outside_the_workflow(WorkOrderStatus from, WorkOrderStatus to)
    {
        Assert.NotNull(WorkOrderRules.CheckTransition(from, to, TechnicianId));
    }

    [Theory]
    [InlineData(WorkOrderStatus.Open)]
    [InlineData(WorkOrderStatus.OnHold)]
    public void Starting_work_requires_an_assigned_technician(WorkOrderStatus from)
    {
        var error = WorkOrderRules.CheckTransition(from, WorkOrderStatus.InProgress, technicianId: null);

        Assert.Equal("Assign a technician before starting work.", error);
    }

    [Theory]
    [InlineData(WorkOrderStatus.Completed)]
    [InlineData(WorkOrderStatus.Cancelled)]
    public void Closed_work_orders_are_final(WorkOrderStatus status)
    {
        Assert.Empty(WorkOrderRules.AllowedTransitions[status]);
        Assert.False(WorkOrderRules.IsOpen(status));
    }

    [Fact]
    public void Every_status_has_transition_rules()
    {
        foreach (var status in Enum.GetValues<WorkOrderStatus>())
        {
            Assert.True(WorkOrderRules.AllowedTransitions.ContainsKey(status), $"No rules for {status}");
        }
    }
}
