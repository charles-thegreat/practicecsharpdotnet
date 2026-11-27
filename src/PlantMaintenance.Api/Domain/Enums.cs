namespace PlantMaintenance.Api.Domain;

public enum WorkOrderPriority
{
    Low,
    Medium,
    High,
    Critical,
}

public enum WorkOrderStatus
{
    Open,
    InProgress,
    OnHold,
    Completed,
    Cancelled,
}

public enum Specialty
{
    Mechanical,
    Electrical,
    Hydraulics,
    Controls,
}

public enum Shift
{
    Day,
    Night,
}
