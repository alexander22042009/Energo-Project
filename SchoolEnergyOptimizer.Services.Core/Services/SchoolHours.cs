namespace SchoolEnergyOptimizer.Services.Core.Services;

/// <summary>
/// The school's timetable: two shifts on weekdays, 07:30–13:00 and 13:00–18:30.
/// An hour of readings counts as school time when it overlaps a shift.
/// </summary>
public static class SchoolHours
{
    /// <summary>First hour slot (07:00–08:00) that overlaps the first shift.</summary>
    public const int FirstHour = 7;

    /// <summary>Last hour slot (18:00–19:00) that overlaps the second shift.</summary>
    public const int LastHour = 18;

    public static bool IsSchoolDay(DateTime day) => day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    public static bool IsSchoolTime(DateTime timestamp) =>
        IsSchoolDay(timestamp) && timestamp.Hour >= FirstHour && timestamp.Hour <= LastHour;
}
