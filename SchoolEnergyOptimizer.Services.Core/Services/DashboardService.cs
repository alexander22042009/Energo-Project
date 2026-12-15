using Microsoft.EntityFrameworkCore;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Services;

public class DashboardService : IDashboardService
{
    /// <summary>An alert at least this far above the baseline is critical.</summary>
    public const decimal CriticalDeviationPercentage = 100m;

    public const int NoteCount = 3;

    /// <summary>An hour is unusual when a meter uses this many times its average for that hour over the previous four weeks.</summary>
    public const decimal AnomalyFactor = 2m;

    private static readonly EnergyType[] KwhTypes = [EnergyType.Electricity, EnergyType.Heating];

    private readonly ApplicationDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public DashboardService(ApplicationDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<DashboardDto> GetAsync(Guid? buildingId = null, CancellationToken cancellationToken = default)
    {
        var today = _timeProvider.GetLocalNow().Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var tomorrow = today.AddDays(1);

        // The same days of last month, so the comparison is fair in the middle of a month.
        var previousStart = monthStart.AddMonths(-1);
        var previousEnd = previousStart.AddDays(Math.Min(today.Day, DateTime.DaysInMonth(previousStart.Year, previousStart.Month)));

        var buildings = await _dbContext.Buildings
            .AsNoTracking()
            .OrderByDescending(b => b.Zones.Count)
            .ThenBy(b => b.Name)
            .Select(b => new { b.Id, b.Name, b.StudentCount })
            .ToListAsync(cancellationToken);
        var building = buildings.FirstOrDefault(b => b.Id == buildingId) ?? buildings.FirstOrDefault();
        var options = buildings.OrderBy(b => b.Name).Select(b => new BuildingOptionDto(b.Id, b.Name)).ToList();

        if (building is null)
        {
            return new DashboardDto(null, null, null, options, monthStart, today, 0, 0, 0, 0, null, 0, 0, null, [], []);
        }

        var readings = _dbContext.Readings.AsNoTracking().Where(r => r.MeterPoint.Zone.BuildingId == building.Id);

        var month = await readings
            .Where(r => r.Timestamp >= monthStart && r.Timestamp < tomorrow)
            .Select(r => new { r.Timestamp, r.Value, r.CalculatedCost, r.MeterPoint.EnergyType, r.MeterPoint.ZoneId })
            .ToListAsync(cancellationToken);
        var monthKwh = month.Where(r => KwhTypes.Contains(r.EnergyType)).Sum(r => r.Value);

        var previousKwh = await readings
            .Where(r => r.Timestamp >= previousStart && r.Timestamp < previousEnd && KwhTypes.Contains(r.MeterPoint.EnergyType))
            .SumAsync(r => (decimal?)r.Value, cancellationToken) ?? 0;

        var electricity = month.Where(r => r.EnergyType == EnergyType.Electricity).ToList();
        var electricityTotal = electricity.Sum(r => r.Value);
        var outsidePercent = electricityTotal == 0
            ? 0
            : (int)Math.Round(electricity.Where(r => !SchoolHours.IsSchoolTime(r.Timestamp)).Sum(r => r.Value) / electricityTotal * 100m);

        var openAlerts = await _dbContext.AnomalyAlerts
            .AsNoTracking()
            .Where(a => !a.IsResolved && a.MeterPoint.Zone.BuildingId == building.Id)
            .OrderByDescending(a => a.DetectedOn)
            .Select(a => new
            {
                a.Id,
                a.DetectedOn,
                a.Description,
                a.DeviationPercentage,
                a.MeterPoint.ZoneId,
                ZoneName = a.MeterPoint.Zone.Name,
                PointName = a.MeterPoint.Name,
                PointsInZone = a.MeterPoint.Zone.MeterPoints.Count,
                a.MeterPoint.EnergyType
            })
            .ToListAsync(cancellationToken);

        var notes = openAlerts
            .Take(NoteCount)
            .Select(a => new DashboardNoteDto(
                a.Id,
                a.DetectedOn,
                NoteTitle(a.ZoneName, a.PointName, a.PointsInZone),
                a.Description,
                a.DeviationPercentage,
                a.DeviationPercentage >= CriticalDeviationPercentage))
            .ToList();
        var criticalZones = openAlerts
            .Where(a => a.DeviationPercentage >= CriticalDeviationPercentage)
            .Select(a => a.ZoneId)
            .ToHashSet();

        var schoolDay = await GetSchoolDayAsync(building.Id, today, cancellationToken);

        var zoneKwh = month
            .Where(r => KwhTypes.Contains(r.EnergyType))
            .GroupBy(r => r.ZoneId)
            .ToDictionary(g => g.Key, g => g.Sum(r => r.Value));
        var zonesWithKwhMeters = await _dbContext.MeterPoints
            .Where(m => m.Zone.BuildingId == building.Id && KwhTypes.Contains(m.EnergyType))
            .Select(m => m.ZoneId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var planZones = await _dbContext.Zones
            .AsNoTracking()
            .Where(z => z.BuildingId == building.Id
                && z.PlanX != null && z.PlanY != null && z.PlanWidth != null && z.PlanHeight != null)
            .ToListAsync(cancellationToken);
        var floors = planZones
            .GroupBy(z => z.Floor)
            .OrderBy(g => g.Key < 0 ? 1 : 0)
            .ThenBy(g => Math.Abs(g.Key))
            .Select(g => new FloorDto(
                g.Key,
                g.OrderBy(z => z.PlanY).ThenBy(z => z.PlanX)
                    .Select(z => new PlanRoomDto(
                        z.Id,
                        z.Name,
                        z.ZoneType,
                        z.PlanX!.Value,
                        z.PlanY!.Value,
                        z.PlanWidth!.Value,
                        z.PlanHeight!.Value,
                        zonesWithKwhMeters.Contains(z.Id) ? zoneKwh.GetValueOrDefault(z.Id) : null,
                        criticalZones.Contains(z.Id)))
                    .ToList()))
            .ToList();

        return new DashboardDto(
            building.Id,
            building.Name,
            building.StudentCount,
            options,
            monthStart,
            today,
            monthKwh,
            previousKwh,
            month.Sum(r => r.CalculatedCost),
            outsidePercent,
            building.StudentCount is > 0 ? Math.Round(monthKwh / building.StudentCount.Value, 1) : null,
            openAlerts.Count,
            openAlerts.Count(a => a.DeviationPercentage >= CriticalDeviationPercentage),
            schoolDay,
            floors,
            notes);
    }

    /// <summary>The building's electricity by hour on the latest school day before today that has readings.</summary>
    private async Task<SchoolDayDto?> GetSchoolDayAsync(Guid buildingId, DateTime today, CancellationToken cancellationToken)
    {
        var electricity = _dbContext.Readings
            .AsNoTracking()
            .Where(r => r.MeterPoint.Zone.BuildingId == buildingId && r.MeterPoint.EnergyType == EnergyType.Electricity);

        var days = await electricity
            .Where(r => r.Timestamp < today && r.Timestamp >= today.AddDays(-14))
            .Select(r => r.Timestamp.Date)
            .Distinct()
            .OrderByDescending(d => d)
            .ToListAsync(cancellationToken);
        var day = days.FirstOrDefault(SchoolHours.IsSchoolDay);
        if (day == default)
        {
            return null;
        }

        var next = day.AddDays(1);
        var history = await electricity
            .Where(r => r.Timestamp >= day.AddDays(-28) && r.Timestamp < next)
            .Select(r => new { r.Id, r.MeterPointId, r.Timestamp, r.Value })
            .ToListAsync(cancellationToken);

        // Usual use of each meter at each hour on school days before this one.
        var usual = history
            .Where(r => r.Timestamp < day && SchoolHours.IsSchoolDay(r.Timestamp.Date))
            .GroupBy(r => (r.MeterPointId, r.Timestamp.Hour))
            .ToDictionary(g => g.Key, g => g.Average(r => r.Value));
        var dayReadings = history.Where(r => r.Timestamp >= day).ToList();

        var meters = await _dbContext.MeterPoints
            .AsNoTracking()
            .Where(m => m.Zone.BuildingId == buildingId)
            .Select(m => new { m.Id, m.Name, ZoneName = m.Zone.Name, PointsInZone = m.Zone.MeterPoints.Count })
            .ToDictionaryAsync(m => m.Id, cancellationToken);
        var readingIds = dayReadings.Select(r => r.Id).ToList();
        var alerts = await _dbContext.AnomalyAlerts
            .AsNoTracking()
            .Where(a => readingIds.Contains(a.ReadingId))
            .Select(a => new { a.ReadingId, a.MeterPointId, a.ExpectedBaselineValue, a.Description })
            .ToListAsync(cancellationToken);

        var hours = Enumerable.Range(0, 24)
            .Select(hour =>
            {
                var inHour = dayReadings.Where(r => r.Timestamp.Hour == hour).ToList();
                var issues = inHour
                    .Select(r => new { Reading = r, Usual = usual.TryGetValue((r.MeterPointId, hour), out var average) ? average : 0m })
                    .Where(x => x.Usual > 0 && x.Reading.Value > x.Usual * AnomalyFactor)
                    .OrderByDescending(x => x.Reading.Value - x.Usual)
                    .Select(x =>
                    {
                        var meter = meters[x.Reading.MeterPointId];

                        // An alert on this meter that day sets the baseline, so the chart and the notes show the same numbers.
                        var meterAlerts = alerts.Where(a => a.MeterPointId == x.Reading.MeterPointId).ToList();
                        var alert = meterAlerts.FirstOrDefault(a => a.ReadingId == x.Reading.Id) ?? meterAlerts.FirstOrDefault();
                        var usual = alert is { ExpectedBaselineValue: > 0 } ? alert.ExpectedBaselineValue : x.Usual;

                        return new HourIssueDto(
                            NoteTitle(meter.ZoneName, meter.Name, meter.PointsInZone),
                            x.Reading.Value,
                            Math.Round(usual, 2),
                            (int)Math.Round((x.Reading.Value - usual) / usual * 100m),
                            alert?.Description);
                    })
                    .ToList();
                return new HourDto(hour, inHour.Sum(r => r.Value), SchoolHours.IsSchoolTime(day.AddHours(hour)), issues.Count > 0, issues);
            })
            .ToList();

        return new SchoolDayDto(day, hours);
    }

    /// <summary>A zone with one meter is named after the zone ("Каб. 204"); otherwise after the meter ("Котел – мазе").</summary>
    private static string NoteTitle(string zoneName, string pointName, int pointsInZone) =>
        pointsInZone == 1 ? zoneName : pointName;
}
