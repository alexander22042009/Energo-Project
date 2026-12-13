using SchoolEnergyOptimizer.Data.Models.Enums;

namespace SchoolEnergyOptimizer.Services.Core.Models;

/// <summary>
/// The start page for one building: this month in kWh and €, a school day by hours,
/// the floor plan coloured by consumption and the newest anomaly notes.
/// Electricity and heating are counted in kWh; water is left out of the kWh totals.
/// </summary>
public record DashboardDto(
    Guid? BuildingId,
    string? BuildingName,
    int? StudentCount,
    IReadOnlyList<BuildingOptionDto> Buildings,
    DateTime MonthStart,
    DateTime Today,
    decimal MonthKwh,
    decimal PreviousMonthKwhToDate,
    decimal MonthCost,
    /// <summary>Share of this month's electricity used outside school time, 0–100.</summary>
    int OutsideSchoolPercent,
    decimal? KwhPerStudent,
    int OpenAlertCount,
    int CriticalAlertCount,
    SchoolDayDto? SchoolDay,
    IReadOnlyList<FloorDto> Floors,
    IReadOnlyList<DashboardNoteDto> Notes);

public record BuildingOptionDto(Guid Id, string Name);

/// <summary>Electricity of the building by hour on the latest school day with readings.</summary>
public record SchoolDayDto(DateTime Date, IReadOnlyList<HourDto> Hours);

/// <summary>One hour of the chart. <see cref="Issues"/> explains why an unusual hour is unusual.</summary>
public record HourDto(int Hour, decimal Kwh, bool IsSchoolTime, bool IsAnomaly, IReadOnlyList<HourIssueDto> Issues);

/// <summary>A meter that used far more than usual in that hour, and the alert text when there is an alert.</summary>
public record HourIssueDto(string Title, decimal Kwh, decimal UsualKwh, int DeviationPercentage, string? Description);

public record FloorDto(int Floor, IReadOnlyList<PlanRoomDto> Rooms);

/// <summary>A zone drawn on the plan, with this month's kWh (null when it has no electricity or heating meters).</summary>
public record PlanRoomDto(
    Guid ZoneId,
    string Name,
    ZoneType ZoneType,
    int X,
    int Y,
    int Width,
    int Height,
    decimal? Kwh,
    bool HasCriticalAlert);

public record DashboardNoteDto(Guid Id, DateTime DetectedOn, string Title, string? Description, decimal DeviationPercentage, bool IsCritical);
