using System.ComponentModel.DataAnnotations;
using PlantMaintenance.Api.Domain;

namespace PlantMaintenance.Api.Contracts;

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class WorkOrderQuery
{
    public WorkOrderStatus? Status { get; init; }
    public WorkOrderPriority? Priority { get; init; }
    public int? EquipmentId { get; init; }
    public int? TechnicianId { get; init; }
    public bool Unassigned { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "Page must be 1 or higher.")]
    public int Page { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; init; } = 20;
}

public record WorkOrderListItem(
    int Id,
    string Title,
    WorkOrderPriority Priority,
    WorkOrderStatus Status,
    string AssetTag,
    string EquipmentName,
    string Line,
    string? TechnicianName,
    DateTime ReportedAt,
    DateOnly? DueDate,
    bool IsOverdue);

public record WorkOrderDetail(
    int Id,
    string Title,
    string Description,
    WorkOrderPriority Priority,
    WorkOrderStatus Status,
    EquipmentRef Equipment,
    TechnicianRef? Technician,
    DateTime ReportedAt,
    DateOnly? DueDate,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    int? DowntimeMinutes,
    bool IsOverdue,
    IReadOnlyList<WorkOrderStatus> AllowedNextStatuses);

public record EquipmentRef(int Id, string AssetTag, string Name, string Line);

public record TechnicianRef(int Id, string Name);

public class CreateWorkOrderRequest
{
    [Required, StringLength(200, MinimumLength = 5)]
    public string Title { get; init; } = "";

    [StringLength(2000)]
    public string Description { get; init; } = "";

    [Required]
    public WorkOrderPriority? Priority { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose the equipment.")]
    public int EquipmentId { get; init; }

    public DateOnly? DueDate { get; init; }
}

public record AssignTechnicianRequest(int? TechnicianId);

public class ChangeStatusRequest
{
    [Required]
    public WorkOrderStatus? Status { get; init; }

    [Range(0, 60 * 24 * 14)]
    public int? DowntimeMinutes { get; init; }
}
