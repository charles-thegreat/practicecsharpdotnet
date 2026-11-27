using Microsoft.EntityFrameworkCore;
using PlantMaintenance.Api.Domain;

namespace PlantMaintenance.Api.Data;

public static class SeedData
{
    private static readonly (string Line, string Prefix, (string Type, string Name)[] Machines)[] Lines =
    [
        ("Stamping", "STP", [
            ("Press", "Transfer press 1"), ("Press", "Transfer press 2"), ("Press", "Tandem press A"),
            ("Press", "Blanking press"), ("Conveyor", "Scrap conveyor"), ("Hoist", "Die change hoist"),
            ("Robot", "Destack robot"), ("Compressor", "Air compressor 1"),
        ]),
        ("Body Weld", "BWD", [
            ("Robot", "Spot weld robot 11"), ("Robot", "Spot weld robot 12"), ("Robot", "Spot weld robot 13"),
            ("Robot", "Sealer robot"), ("Welder", "Stud welder"), ("Welder", "Seam welder"),
            ("Conveyor", "Body conveyor BW-1"), ("Fixture", "Framing jig"), ("Pump", "Weld coolant pump"),
        ]),
        ("Paint", "PNT", [
            ("Booth", "Basecoat booth"), ("Booth", "Clearcoat booth"), ("Oven", "Curing oven 1"),
            ("Oven", "Curing oven 2"), ("Pump", "Paint circulation pump"), ("Robot", "Paint robot 21"),
            ("Robot", "Paint robot 22"), ("Conveyor", "Paint conveyor"),
        ]),
        ("Assembly 1", "AS1", [
            ("Conveyor", "Main line conveyor A1"), ("Nutrunner", "Wheel nutrunner"), ("Nutrunner", "Seat nutrunner"),
            ("AGV", "Kitting AGV 1"), ("AGV", "Kitting AGV 2"), ("Hoist", "Engine marriage hoist"),
            ("Tester", "Brake roll tester"), ("Fill", "Fluid fill station"), ("Robot", "Glass install robot"),
        ]),
        ("Assembly 2", "AS2", [
            ("Conveyor", "Main line conveyor A2"), ("Nutrunner", "Door nutrunner"), ("AGV", "Kitting AGV 3"),
            ("Hoist", "Dash install hoist"), ("Tester", "Wheel alignment tester"), ("Fill", "Refrigerant fill station"),
            ("Robot", "Windshield urethane robot"), ("Tester", "Water leak test booth"),
        ]),
        ("Powertrain", "PWT", [
            ("CNC", "Block machining center 1"), ("CNC", "Block machining center 2"), ("CNC", "Head machining center"),
            ("Press", "Bearing press"), ("Washer", "Parts washer"), ("Tester", "Engine hot test"),
            ("Pump", "Coolant pump PT"), ("Compressor", "Air compressor 2"),
        ]),
    ];

    private static readonly (string Name, Specialty Specialty, Shift Shift, bool Active)[] TechnicianRows =
    [
        ("Maria Gonzalez", Specialty.Mechanical, Shift.Day, true),
        ("James Carter", Specialty.Electrical, Shift.Day, true),
        ("Aiko Tanaka", Specialty.Controls, Shift.Day, true),
        ("Devon Brooks", Specialty.Hydraulics, Shift.Day, true),
        ("Priya Patel", Specialty.Controls, Shift.Night, true),
        ("Luis Ramirez", Specialty.Mechanical, Shift.Night, true),
        ("Hannah Schmidt", Specialty.Electrical, Shift.Night, true),
        ("Marcus Lee", Specialty.Mechanical, Shift.Day, true),
        ("Fatima Hassan", Specialty.Hydraulics, Shift.Night, true),
        ("Tyler Nguyen", Specialty.Electrical, Shift.Day, true),
        ("Grace Okafor", Specialty.Controls, Shift.Night, true),
        ("Ben Walker", Specialty.Mechanical, Shift.Night, true),
        ("Sofia Rossi", Specialty.Electrical, Shift.Day, true),
        ("Kenji Watanabe", Specialty.Mechanical, Shift.Day, false),
    ];

    private static readonly string[] Problems =
    [
        "Abnormal noise", "Overheating", "Hydraulic leak", "Air leak", "Sensor fault", "Proximity switch failed",
        "E-stop tripped repeatedly", "Fault code on HMI", "Belt worn", "Bearing vibration", "Low air pressure",
        "Calibration drift", "Coolant leak", "Motor tripping overload", "Guard interlock fault", "Cycle time slow",
        "Lubrication system alarm", "Cable damaged", "Light curtain fault", "PM: monthly inspection",
        "PM: lubricate and adjust", "PM: replace filters",
    ];

    public static async Task EnsureSeededAsync(AppDbContext db, TimeProvider clock, int workOrderCount, ILogger logger)
    {
        if (await db.Equipment.AnyAsync())
        {
            return;
        }

        logger.LogInformation("Seeding sample data ({Count} work orders). This runs once.", workOrderCount);
        var random = new Random(20261126);
        var now = clock.GetUtcNow().UtcDateTime;

        var equipment = Lines
            .SelectMany(l => l.Machines.Select((m, i) => new Equipment
            {
                AssetTag = $"{l.Prefix}-{101 + i}",
                Name = m.Name,
                Line = l.Line,
                Type = m.Type,
            }))
            .ToList();
        equipment[^1].IsActive = false;

        var technicians = TechnicianRows
            .Select(t => new Technician { Name = t.Name, Specialty = t.Specialty, Shift = t.Shift, IsActive = t.Active })
            .ToList();

        db.Equipment.AddRange(equipment);
        db.Technicians.AddRange(technicians);
        await db.SaveChangesAsync();

        var activeTechnicians = technicians.Where(t => t.IsActive).ToList();
        var activeEquipment = equipment.Where(e => e.IsActive).ToList();

        db.ChangeTracker.AutoDetectChangesEnabled = false;
        const int batchSize = 2000;
        var batch = new List<WorkOrder>(batchSize);

        for (var i = 0; i < workOrderCount; i++)
        {
            batch.Add(CreateWorkOrder(random, now, activeEquipment, activeTechnicians, technicians));
            if (batch.Count == batchSize || i == workOrderCount - 1)
            {
                db.WorkOrders.AddRange(batch);
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
                batch.Clear();
            }
        }

        db.ChangeTracker.AutoDetectChangesEnabled = true;
        logger.LogInformation("Seeding finished.");
    }

    private static WorkOrder CreateWorkOrder(
        Random random, DateTime now, List<Equipment> equipment, List<Technician> active, List<Technician> all)
    {
        var machine = equipment[random.Next(equipment.Count)];
        var priority = random.Next(100) switch
        {
            < 30 => WorkOrderPriority.Low,
            < 70 => WorkOrderPriority.Medium,
            < 92 => WorkOrderPriority.High,
            _ => WorkOrderPriority.Critical,
        };

        // Most work orders are old and finished; the last few weeks hold the open work.
        var ageDays = random.Next(100) < 4 ? random.NextDouble() * 21 : random.NextDouble() * 730;
        var reportedAt = now.AddDays(-ageDays).AddSeconds(-random.Next(3600));
        var dueDate = DateOnly.FromDateTime(reportedAt).AddDays(priority switch
        {
            WorkOrderPriority.Critical => 1,
            WorkOrderPriority.High => 3,
            WorkOrderPriority.Medium => 7,
            _ => 14,
        });

        var problem = Problems[random.Next(Problems.Length)];
        var workOrder = new WorkOrder
        {
            Title = $"{problem} - {machine.Name}",
            Description = $"{problem} reported on {machine.AssetTag} ({machine.Line}).",
            Priority = priority,
            EquipmentId = machine.Id,
            ReportedAt = reportedAt,
            DueDate = dueDate,
        };

        // Repair time from report to completion: mostly hours, sometimes several days.
        var repairHours = priority switch
        {
            WorkOrderPriority.Critical => 1 + random.NextDouble() * 10,
            WorkOrderPriority.High => 2 + random.NextDouble() * 30,
            WorkOrderPriority.Medium => 4 + random.NextDouble() * 90,
            _ => 8 + random.NextDouble() * 200,
        };
        var finishedBy = reportedAt.AddHours(repairHours);

        if (finishedBy < now && random.Next(1000) < 997)
        {
            var cancelled = random.Next(100) < 4;
            workOrder.Status = cancelled ? WorkOrderStatus.Cancelled : WorkOrderStatus.Completed;
            if (!cancelled)
            {
                // Older work orders may belong to a technician who has since left.
                workOrder.TechnicianId = all[random.Next(all.Count)].Id;
                workOrder.StartedAt = reportedAt.AddHours(repairHours * random.NextDouble() * 0.3);
                workOrder.CompletedAt = finishedBy;
                workOrder.DowntimeMinutes = priority switch
                {
                    WorkOrderPriority.Critical => 30 + random.Next(480),
                    WorkOrderPriority.High => random.Next(240),
                    WorkOrderPriority.Medium => random.Next(100) < 50 ? 0 : random.Next(90),
                    _ => 0,
                };
            }
        }
        else
        {
            workOrder.Status = random.Next(100) switch
            {
                < 45 => WorkOrderStatus.Open,
                < 85 => WorkOrderStatus.InProgress,
                _ => WorkOrderStatus.OnHold,
            };

            var assigned = workOrder.Status != WorkOrderStatus.Open || random.Next(100) < 40;
            if (assigned)
            {
                workOrder.TechnicianId = active[random.Next(active.Count)].Id;
            }

            if (workOrder.Status != WorkOrderStatus.Open)
            {
                workOrder.StartedAt = reportedAt.AddHours(random.NextDouble() * 4);
            }
        }

        return workOrder;
    }
}
