using PlantMaintenance.Api.Domain;

namespace PlantMaintenance.Api.Contracts;

public record EquipmentSummary(
    int Id,
    string AssetTag,
    string Name,
    string Line,
    string Type,
    bool IsActive,
    int OpenWorkOrders,
    int DowntimeMinutesLast90Days);

public record EquipmentDetail(
    int Id,
    string AssetTag,
    string Name,
    string Line,
    string Type,
    bool IsActive,
    IReadOnlyList<WorkOrderListItem> RecentWorkOrders);

public record TechnicianSummary(int Id, string Name, Specialty Specialty, Shift Shift, bool IsActive, int OpenAssignments);

public record CountByKey(string Key, int Count);

public record Dashboard(
    int Open,
    int InProgress,
    int OnHold,
    int Overdue,
    int Unassigned,
    int CompletedLast7Days,
    IReadOnlyList<CountByKey> OpenByPriority,
    IReadOnlyList<CountByKey> OpenByLine);

public record RepairTimeRow(int EquipmentId, string AssetTag, string EquipmentName, string Line, int CompletedCount, double AverageRepairHours);

public record RepairTimeReport(int Days, double? AverageRepairHours, IReadOnlyList<RepairTimeRow> ByEquipment);
