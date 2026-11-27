using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PlantMaintenance.Api.Data;
using PlantMaintenance.Api.Domain;

namespace PlantMaintenance.Api.Tests;

/// <summary>
/// A fresh in-memory SQLite database per test, built by the real SQLite migrations,
/// with a little reference data.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly DbContextOptions<SqliteDbContext> _options;

    public int ActiveEquipmentId { get; }
    public int InactiveEquipmentId { get; }
    public int ActiveTechnicianId { get; }
    public int InactiveTechnicianId { get; }

    public TestDatabase()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<SqliteDbContext>().UseSqlite(_connection).Options;

        using var db = CreateContext();
        db.Database.Migrate();

        var press = new Equipment { AssetTag = "STP-101", Name = "Transfer press 1", Line = "Stamping", Type = "Press" };
        var retired = new Equipment { AssetTag = "STP-199", Name = "Old press", Line = "Stamping", Type = "Press", IsActive = false };
        var maria = new Technician { Name = "Maria Gonzalez", Specialty = Specialty.Mechanical };
        var former = new Technician { Name = "Former Tech", Specialty = Specialty.Electrical, IsActive = false };
        db.AddRange(press, retired, maria, former);
        db.SaveChanges();

        ActiveEquipmentId = press.Id;
        InactiveEquipmentId = retired.Id;
        ActiveTechnicianId = maria.Id;
        InactiveTechnicianId = former.Id;
    }

    public AppDbContext CreateContext() => new SqliteDbContext(_options);

    public async Task<int> AddWorkOrderAsync(WorkOrderStatus status, int? technicianId, DateTime reportedAt)
    {
        await using var db = CreateContext();
        var workOrder = new WorkOrder
        {
            Title = "Hydraulic leak on press",
            Priority = WorkOrderPriority.High,
            Status = status,
            EquipmentId = ActiveEquipmentId,
            TechnicianId = technicianId,
            ReportedAt = reportedAt,
        };
        db.WorkOrders.Add(workOrder);
        await db.SaveChangesAsync();
        return workOrder.Id;
    }

    public async Task<WorkOrder> ReadAsync(int id)
    {
        await using var db = CreateContext();
        return await db.WorkOrders.AsNoTracking().SingleAsync(w => w.Id == id);
    }

    public void Dispose() => _connection.Dispose();
}
