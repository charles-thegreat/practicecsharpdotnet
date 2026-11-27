using Microsoft.EntityFrameworkCore;
using PlantMaintenance.Api.Contracts;
using PlantMaintenance.Api.Data;
using PlantMaintenance.Api.Domain;

namespace PlantMaintenance.Api.Services;

public interface IReportService
{
    Task<Dashboard> GetDashboardAsync(CancellationToken ct = default);
    Task<RepairTimeReport> GetRepairTimeAsync(int days, CancellationToken ct = default);
}

public class ReportService(AppDbContext db, TimeProvider clock) : IReportService
{
    public async Task<Dashboard> GetDashboardAsync(CancellationToken ct = default)
    {
        var today = PlantClock.Today(clock);
        var weekAgo = clock.GetUtcNow().UtcDateTime.AddDays(-7);
        var open = db.WorkOrders.Where(w => WorkOrderRules.OpenStatuses.Contains(w.Status));

        var byStatus = await open
            .GroupBy(w => w.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var byPriority = await open
            .GroupBy(w => w.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var byLine = await open
            .GroupBy(w => w.Equipment.Line)
            .Select(g => new CountByKey(g.Key, g.Count()))
            .ToListAsync(ct);

        var overdue = await open.CountAsync(w => w.DueDate < today, ct);
        var unassigned = await open.CountAsync(w => w.TechnicianId == null, ct);
        var completedLastWeek = await db.WorkOrders.CountAsync(
            w => w.Status == WorkOrderStatus.Completed && w.CompletedAt >= weekAgo, ct);

        int CountFor(WorkOrderStatus status) => byStatus.FirstOrDefault(s => s.Status == status)?.Count ?? 0;

        return new Dashboard(
            CountFor(WorkOrderStatus.Open),
            CountFor(WorkOrderStatus.InProgress),
            CountFor(WorkOrderStatus.OnHold),
            overdue,
            unassigned,
            completedLastWeek,
            Enum.GetValues<WorkOrderPriority>()
                .Reverse()
                .Select(p => new CountByKey(p.ToString(), byPriority.FirstOrDefault(x => x.Priority == p)?.Count ?? 0))
                .ToList(),
            byLine.OrderByDescending(x => x.Count).ToList());
    }

    public async Task<RepairTimeReport> GetRepairTimeAsync(int days, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().UtcDateTime.AddDays(-days);

        var completed = await db.WorkOrders
            .AsNoTracking()
            .Where(w => w.Status == WorkOrderStatus.Completed && w.CompletedAt >= since)
            .Select(w => new
            {
                w.EquipmentId,
                w.Equipment.AssetTag,
                w.Equipment.Name,
                w.Equipment.Line,
                w.ReportedAt,
                CompletedAt = w.CompletedAt!.Value,
            })
            .ToListAsync(ct);

        var rows = completed
            .GroupBy(w => new { w.EquipmentId, w.AssetTag, w.Name, w.Line })
            .Select(g => new RepairTimeRow(
                g.Key.EquipmentId,
                g.Key.AssetTag,
                g.Key.Name,
                g.Key.Line,
                g.Count(),
                Math.Round(g.Average(w => (w.CompletedAt - w.ReportedAt).TotalHours), 1)))
            .OrderByDescending(r => r.AverageRepairHours)
            .ToList();

        double? overall = completed.Count == 0
            ? null
            : Math.Round(completed.Average(w => (w.CompletedAt - w.ReportedAt).TotalHours), 1);

        return new RepairTimeReport(days, overall, rows);
    }
}
