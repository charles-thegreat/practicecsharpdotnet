namespace PlantMaintenance.Api.Domain;

public class WorkOrder
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public WorkOrderPriority Priority { get; set; }
    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Open;

    public int EquipmentId { get; set; }
    public Equipment Equipment { get; set; } = null!;

    public int? TechnicianId { get; set; }
    public Technician? Technician { get; set; }

    public DateTime ReportedAt { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int? DowntimeMinutes { get; set; }
}
