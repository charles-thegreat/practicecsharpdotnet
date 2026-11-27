namespace PlantMaintenance.Api.Domain;

public class Technician
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public Specialty Specialty { get; set; }
    public Shift Shift { get; set; }
    public bool IsActive { get; set; } = true;

    public List<WorkOrder> WorkOrders { get; set; } = [];
}
