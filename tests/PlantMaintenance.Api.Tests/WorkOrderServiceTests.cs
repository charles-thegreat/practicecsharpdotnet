using Microsoft.Extensions.Time.Testing;
using PlantMaintenance.Api.Contracts;
using PlantMaintenance.Api.Domain;
using PlantMaintenance.Api.Services;

namespace PlantMaintenance.Api.Tests;

public sealed class WorkOrderServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 14, 30, 0, TimeSpan.Zero);

    private readonly TestDatabase _database = new();
    private readonly FakeTimeProvider _clock = new(Now);

    public void Dispose() => _database.Dispose();

    private WorkOrderService CreateService(out IDisposable context)
    {
        var db = _database.CreateContext();
        context = db;
        return new WorkOrderService(db, _clock);
    }

    [Fact]
    public async Task Create_records_the_reported_time_from_the_clock()
    {
        var service = CreateService(out var context);
        using var _ = context;

        var result = await service.CreateAsync(new CreateWorkOrderRequest
        {
            Title = "Belt slipping on conveyor",
            Priority = WorkOrderPriority.Medium,
            EquipmentId = _database.ActiveEquipmentId,
            DueDate = new DateOnly(2026, 3, 12),
        });

        Assert.Equal(ResultStatus.Ok, result.Status);
        var saved = await _database.ReadAsync(result.Value!.Id);
        Assert.Equal(Now.UtcDateTime, saved.ReportedAt);
        Assert.Equal(WorkOrderStatus.Open, saved.Status);
    }

    [Fact]
    public async Task Create_rejects_a_due_date_in_the_past()
    {
        var service = CreateService(out var context);
        using var _ = context;

        var result = await service.CreateAsync(new CreateWorkOrderRequest
        {
            Title = "Belt slipping on conveyor",
            Priority = WorkOrderPriority.Medium,
            EquipmentId = _database.ActiveEquipmentId,
            DueDate = new DateOnly(2026, 3, 9),
        });

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.True(result.Errors!.ContainsKey(nameof(CreateWorkOrderRequest.DueDate)));
    }

    [Fact]
    public async Task Create_rejects_inactive_equipment()
    {
        var service = CreateService(out var context);
        using var _ = context;

        var result = await service.CreateAsync(new CreateWorkOrderRequest
        {
            Title = "Belt slipping on conveyor",
            Priority = WorkOrderPriority.Low,
            EquipmentId = _database.InactiveEquipmentId,
        });

        Assert.Equal(ResultStatus.Invalid, result.Status);
    }

    [Fact]
    public async Task Assigning_an_inactive_technician_is_rejected()
    {
        var id = await _database.AddWorkOrderAsync(WorkOrderStatus.Open, technicianId: null, Now.UtcDateTime.AddHours(-2));
        var service = CreateService(out var context);
        using var _ = context;

        var result = await service.AssignAsync(id, _database.InactiveTechnicianId);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Null((await _database.ReadAsync(id)).TechnicianId);
    }

    [Fact]
    public async Task Resuming_work_keeps_the_original_start_time()
    {
        var id = await _database.AddWorkOrderAsync(WorkOrderStatus.Open, _database.ActiveTechnicianId, Now.UtcDateTime.AddHours(-5));
        var service = CreateService(out var context);
        using var _ = context;

        await service.ChangeStatusAsync(id, new ChangeStatusRequest { Status = WorkOrderStatus.InProgress });
        _clock.Advance(TimeSpan.FromHours(1));
        await service.ChangeStatusAsync(id, new ChangeStatusRequest { Status = WorkOrderStatus.OnHold });
        _clock.Advance(TimeSpan.FromHours(1));
        await service.ChangeStatusAsync(id, new ChangeStatusRequest { Status = WorkOrderStatus.InProgress });

        var saved = await _database.ReadAsync(id);
        Assert.Equal(WorkOrderStatus.InProgress, saved.Status);
        Assert.Equal(Now.UtcDateTime, saved.StartedAt);
    }

    [Fact]
    public async Task Completing_records_the_completion_time_and_downtime()
    {
        var id = await _database.AddWorkOrderAsync(WorkOrderStatus.InProgress, _database.ActiveTechnicianId, Now.UtcDateTime.AddDays(-1));
        var service = CreateService(out var context);
        using var _ = context;

        var result = await service.ChangeStatusAsync(
            id, new ChangeStatusRequest { Status = WorkOrderStatus.Completed, DowntimeMinutes = 90 });

        Assert.Equal(ResultStatus.Ok, result.Status);
        var saved = await _database.ReadAsync(id);
        Assert.Equal(Now.UtcDateTime, saved.CompletedAt);
        Assert.Equal(90, saved.DowntimeMinutes);
    }

    [Fact]
    public async Task Completing_without_downtime_is_rejected()
    {
        var id = await _database.AddWorkOrderAsync(WorkOrderStatus.InProgress, _database.ActiveTechnicianId, Now.UtcDateTime.AddDays(-1));
        var service = CreateService(out var context);
        using var _ = context;

        var result = await service.ChangeStatusAsync(id, new ChangeStatusRequest { Status = WorkOrderStatus.Completed });

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal(WorkOrderStatus.InProgress, (await _database.ReadAsync(id)).Status);
    }

    [Fact]
    public async Task Unassigned_filter_returns_only_unassigned_work_orders()
    {
        await _database.AddWorkOrderAsync(WorkOrderStatus.Open, technicianId: null, Now.UtcDateTime.AddHours(-3));
        await _database.AddWorkOrderAsync(WorkOrderStatus.Open, _database.ActiveTechnicianId, Now.UtcDateTime.AddHours(-2));
        await _database.AddWorkOrderAsync(WorkOrderStatus.Open, technicianId: null, Now.UtcDateTime.AddHours(-1));
        var service = CreateService(out var context);
        using var _ = context;

        var page = await service.ListAsync(new WorkOrderQuery { Unassigned = true });

        Assert.Equal(2, page.TotalCount);
        Assert.All(page.Items, item => Assert.Null(item.TechnicianName));
    }
}
