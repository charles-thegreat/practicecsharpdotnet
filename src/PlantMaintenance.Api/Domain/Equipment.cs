namespace PlantMaintenance.Api.Domain;

public class Equipment
{
    public int Id { get; set; }
    public required string AssetTag { get; set; }
    public required string Name { get; set; }
    public required string Line { get; set; }
    public required string Type { get; set; }
    public bool IsActive { get; set; } = true;

    public List<WorkOrder> WorkOrders { get; set; } = [];
}
