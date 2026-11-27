using Microsoft.EntityFrameworkCore;
using PlantMaintenance.Api.Contracts;
using PlantMaintenance.Api.Data;
using PlantMaintenance.Api.Domain;

namespace PlantMaintenance.Api.Services;

public interface IEquipmentService
{
    Task<List<EquipmentSummary>> ListAsync(CancellationToken ct = default);
    Task<EquipmentDetail?> GetAsync(int id, CancellationToken ct = default);
}

public class EquipmentService(AppDbContext db, TimeProvider clock) : IEquipmentService
{
    public async Task<List<EquipmentSummary>> ListAsync(CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().UtcDateTime.AddDays(-90);

        return await db.Equipment
            .AsNoTracking()
            .OrderBy(e => e.Line)
            .ThenBy(e => e.AssetTag)
            .Select(e => new EquipmentSummary(
                e.Id,
                e.AssetTag,
                e.Name,
                e.Line,
                e.Type,
                e.IsActive,
                e.WorkOrders.Count(w => WorkOrderRules.OpenStatuses.Contains(w.Status)),
                e.WorkOrders
                    .Where(w => w.CompletedAt >= since)
                    .Sum(w => w.DowntimeMinutes ?? 0)))
            .ToListAsync(ct);
    }

    public async Task<EquipmentDetail?> GetAsync(int id, CancellationToken ct = default)
    {
        var equipment = await db.Equipment.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);
        if (equipment is null)
        {
            return null;
        }

        var recent = await WorkOrderService.ProjectToListItems(
                db.WorkOrders
                    .AsNoTracking()
                    .Where(w => w.EquipmentId == id)
                    .OrderByDescending(w => w.ReportedAt)
                    .Take(10),
                PlantClock.Today(clock))
            .ToListAsync(ct);

        return new EquipmentDetail(
            equipment.Id, equipment.AssetTag, equipment.Name, equipment.Line, equipment.Type, equipment.IsActive, recent);
    }
}
