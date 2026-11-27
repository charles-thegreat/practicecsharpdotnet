using Microsoft.EntityFrameworkCore;
using PlantMaintenance.Api.Contracts;
using PlantMaintenance.Api.Data;
using PlantMaintenance.Api.Domain;

namespace PlantMaintenance.Api.Services;

public interface ITechnicianService
{
    Task<List<TechnicianSummary>> ListAsync(CancellationToken ct = default);
}

public class TechnicianService(AppDbContext db) : ITechnicianService
{
    public async Task<List<TechnicianSummary>> ListAsync(CancellationToken ct = default) =>
        await db.Technicians
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TechnicianSummary(
                t.Id,
                t.Name,
                t.Specialty,
                t.Shift,
                t.IsActive,
                t.WorkOrders.Count(w => WorkOrderRules.OpenStatuses.Contains(w.Status))))
            .ToListAsync(ct);
}
