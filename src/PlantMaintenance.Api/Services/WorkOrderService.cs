using Microsoft.EntityFrameworkCore;
using PlantMaintenance.Api.Contracts;
using PlantMaintenance.Api.Data;
using PlantMaintenance.Api.Domain;

namespace PlantMaintenance.Api.Services;

public interface IWorkOrderService
{
    Task<PagedResult<WorkOrderListItem>> ListAsync(WorkOrderQuery query, CancellationToken ct = default);
    Task<WorkOrderDetail?> GetAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<WorkOrderDetail>> CreateAsync(CreateWorkOrderRequest request, CancellationToken ct = default);
    Task<ServiceResult<WorkOrderDetail>> AssignAsync(int id, int? technicianId, CancellationToken ct = default);
    Task<ServiceResult<WorkOrderDetail>> ChangeStatusAsync(int id, ChangeStatusRequest request, CancellationToken ct = default);
}

public class WorkOrderService(AppDbContext db, TimeProvider clock) : IWorkOrderService
{
    public async Task<PagedResult<WorkOrderListItem>> ListAsync(WorkOrderQuery query, CancellationToken ct = default)
    {
        var workOrders = db.WorkOrders.AsNoTracking();

        if (query.Status is { } status)
        {
            workOrders = workOrders.Where(w => w.Status == status);
        }

        if (query.Priority is { } priority)
        {
            workOrders = workOrders.Where(w => w.Priority == priority);
        }

        if (query.EquipmentId is { } equipmentId)
        {
            workOrders = workOrders.Where(w => w.EquipmentId == equipmentId);
        }

        if (query.Unassigned)
        {
            workOrders = workOrders.Where(w => w.TechnicianId == null);
        }
        else if (query.TechnicianId is { } technicianId)
        {
            workOrders = workOrders.Where(w => w.TechnicianId == technicianId);
        }

        var total = await workOrders.CountAsync(ct);
        var items = await ProjectToListItems(
                workOrders
                    .OrderByDescending(w => w.ReportedAt)
                    .ThenByDescending(w => w.Id)
                    .Skip((query.Page - 1) * query.PageSize)
                    .Take(query.PageSize),
                PlantClock.Today(clock))
            .ToListAsync(ct);

        return new PagedResult<WorkOrderListItem>(items, query.Page, query.PageSize, total);
    }

    public async Task<WorkOrderDetail?> GetAsync(int id, CancellationToken ct = default)
    {
        var workOrder = await db.WorkOrders
            .AsNoTracking()
            .Include(w => w.Equipment)
            .Include(w => w.Technician)
            .FirstOrDefaultAsync(w => w.Id == id, ct);

        return workOrder is null ? null : ToDetail(workOrder);
    }

    public async Task<ServiceResult<WorkOrderDetail>> CreateAsync(CreateWorkOrderRequest request, CancellationToken ct = default)
    {
        var equipment = await db.Equipment.FirstOrDefaultAsync(e => e.Id == request.EquipmentId, ct);
        if (equipment is null || !equipment.IsActive)
        {
            return ServiceResult<WorkOrderDetail>.Invalid(nameof(request.EquipmentId), "Choose active equipment.");
        }

        var today = PlantClock.Today(clock);
        if (request.DueDate is { } due && due < today)
        {
            return ServiceResult<WorkOrderDetail>.Invalid(nameof(request.DueDate), "The due date can't be in the past.");
        }

        var workOrder = new WorkOrder
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Priority = request.Priority!.Value,
            EquipmentId = equipment.Id,
            Equipment = equipment,
            ReportedAt = clock.GetUtcNow().UtcDateTime,
            DueDate = request.DueDate,
        };

        db.WorkOrders.Add(workOrder);
        await db.SaveChangesAsync(ct);
        return ServiceResult<WorkOrderDetail>.Ok(ToDetail(workOrder));
    }

    public async Task<ServiceResult<WorkOrderDetail>> AssignAsync(int id, int? technicianId, CancellationToken ct = default)
    {
        var workOrder = await LoadTrackedAsync(id, ct);
        if (workOrder is null)
        {
            return ServiceResult<WorkOrderDetail>.NotFound();
        }

        if (!WorkOrderRules.IsOpen(workOrder.Status))
        {
            return ServiceResult<WorkOrderDetail>.Conflict($"A work order that is {workOrder.Status} can't be reassigned.");
        }

        if (technicianId is null)
        {
            if (workOrder.Status == WorkOrderStatus.InProgress)
            {
                return ServiceResult<WorkOrderDetail>.Conflict("Put the work order on hold before unassigning it.");
            }

            workOrder.TechnicianId = null;
            workOrder.Technician = null;
        }
        else
        {
            var technician = await db.Technicians.FirstOrDefaultAsync(t => t.Id == technicianId, ct);
            if (technician is null || !technician.IsActive)
            {
                return ServiceResult<WorkOrderDetail>.Invalid("TechnicianId", "Choose an active technician.");
            }

            workOrder.Technician = technician;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult<WorkOrderDetail>.Ok(ToDetail(workOrder));
    }

    public async Task<ServiceResult<WorkOrderDetail>> ChangeStatusAsync(int id, ChangeStatusRequest request, CancellationToken ct = default)
    {
        var workOrder = await LoadTrackedAsync(id, ct);
        if (workOrder is null)
        {
            return ServiceResult<WorkOrderDetail>.NotFound();
        }

        var newStatus = request.Status!.Value;
        var problem = WorkOrderRules.CheckTransition(workOrder.Status, newStatus, workOrder.TechnicianId);
        if (problem is not null)
        {
            return ServiceResult<WorkOrderDetail>.Conflict(problem);
        }

        if (newStatus == WorkOrderStatus.Completed && request.DowntimeMinutes is null)
        {
            return ServiceResult<WorkOrderDetail>.Invalid(
                nameof(request.DowntimeMinutes), "Enter how many minutes the equipment was down (0 if none).");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        workOrder.Status = newStatus;
        if (newStatus == WorkOrderStatus.InProgress)
        {
            workOrder.StartedAt ??= now;
        }
        else if (newStatus == WorkOrderStatus.Completed)
        {
            workOrder.CompletedAt = now;
            workOrder.DowntimeMinutes = request.DowntimeMinutes;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult<WorkOrderDetail>.Ok(ToDetail(workOrder));
    }

    private Task<WorkOrder?> LoadTrackedAsync(int id, CancellationToken ct) =>
        db.WorkOrders
            .Include(w => w.Equipment)
            .Include(w => w.Technician)
            .FirstOrDefaultAsync(w => w.Id == id, ct);

    private WorkOrderDetail ToDetail(WorkOrder w)
    {
        var today = PlantClock.Today(clock);
        return new WorkOrderDetail(
            w.Id,
            w.Title,
            w.Description,
            w.Priority,
            w.Status,
            new EquipmentRef(w.Equipment.Id, w.Equipment.AssetTag, w.Equipment.Name, w.Equipment.Line),
            w.Technician is null ? null : new TechnicianRef(w.Technician.Id, w.Technician.Name),
            w.ReportedAt,
            w.DueDate,
            w.StartedAt,
            w.CompletedAt,
            w.DowntimeMinutes,
            WorkOrderRules.IsOpen(w.Status) && w.DueDate < today,
            WorkOrderRules.AllowedTransitions[w.Status]);
    }

    internal static IQueryable<WorkOrderListItem> ProjectToListItems(IQueryable<WorkOrder> workOrders, DateOnly today) =>
        workOrders.Select(w => new WorkOrderListItem(
            w.Id,
            w.Title,
            w.Priority,
            w.Status,
            w.Equipment.AssetTag,
            w.Equipment.Name,
            w.Equipment.Line,
            w.Technician == null ? null : w.Technician.Name,
            w.ReportedAt,
            w.DueDate,
            WorkOrderRules.OpenStatuses.Contains(w.Status) && w.DueDate < today));
}
