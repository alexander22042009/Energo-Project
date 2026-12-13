using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Services;

/// <summary>
/// A made-up school for demonstrations. Electricity is read every hour and follows the school day
/// (two shifts, 07:30–18:30), heating and water once a day. Three unusual readings get anomaly alerts,
/// one of them the computer lab left on overnight.
/// </summary>
public class DemoDataSeeder : IDemoDataSeeder
{
    /// <summary>Same seed every time, so the demo looks the same on every machine.</summary>
    private const int RandomSeed = 2026;

    /// <summary>Share of a room's peak hourly use in each hour of a school day (index = hour).</summary>
    private static readonly decimal[] SchoolDayProfile =
    [
        0.08m, 0.07m, 0.07m, 0.07m, 0.08m, 0.12m, 0.33m, 0.72m, 0.93m, 1.00m, 0.97m, 0.91m,
        0.83m, 0.76m, 0.87m, 0.93m, 0.86m, 0.74m, 0.45m, 0.20m, 0.14m, 0.10m, 0.08m, 0.08m
    ];

    /// <summary>Weekends and nights: standby only.</summary>
    private const decimal StandbyShare = 0.08m;

    private readonly ApplicationDbContext _dbContext;
    private readonly DemoDataOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DemoDataSeeder> _logger;

    public DemoDataSeeder(
        ApplicationDbContext dbContext,
        IOptions<DemoDataOptions> options,
        TimeProvider timeProvider,
        ILogger<DemoDataSeeder> logger)
    {
        _dbContext = dbContext;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled || await _dbContext.Buildings.AnyAsync(cancellationToken))
        {
            return;
        }

        var administratorId = await (
            from userRole in _dbContext.UserRoles
            join role in _dbContext.Roles on userRole.RoleId equals role.Id
            where role.Name == RoleNames.Administrator
            select (Guid?)userRole.UserId).FirstOrDefaultAsync(cancellationToken);
        if (administratorId is null)
        {
            _logger.LogWarning("No demo data is seeded: there is no administrator to record the readings.");
            return;
        }

        var tariffs = CreateTariffs();
        var meters = CreateSchool();
        var builder = new ReadingBuilder(tariffs, administratorId.Value, new Random(RandomSeed));
        CreateReadings(builder, meters);
        var alerts = CreateAlerts(builder, meters);

        _dbContext.Tariffs.AddRange(tariffs);
        _dbContext.Readings.AddRange(builder.Readings);
        _dbContext.AnomalyAlerts.AddRange(alerts);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Seeded demo data: {MeterPoints} meter points, {Tariffs} tariffs, {Readings} readings and {Alerts} alerts.",
            meters.Count,
            tariffs.Count,
            builder.Readings.Count,
            alerts.Count);
    }

    private static List<Tariff> CreateTariffs() =>
    [
        Tariff("Електроенергия 2025 – дневна", EnergyType.Electricity, 0.22m, new DateTime(2025, 1, 1), new DateTime(2025, 12, 31)),
        Tariff("Електроенергия 2025 – нощна", EnergyType.Electricity, 0.11m, new DateTime(2025, 1, 1), new DateTime(2025, 12, 31), night: true),
        Tariff("Електроенергия – дневна", EnergyType.Electricity, 0.25m, new DateTime(2026, 1, 1)),
        Tariff("Електроенергия – нощна", EnergyType.Electricity, 0.13m, new DateTime(2026, 1, 1), night: true),
        Tariff("Топлоенергия", EnergyType.Heating, 0.09m, new DateTime(2026, 1, 1)),
        Tariff("Вода", EnergyType.Water, 1.85m, new DateTime(2026, 1, 1))
    ];

    private static Tariff Tariff(string name, EnergyType type, decimal price, DateTime from, DateTime? to = null, bool night = false) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            EnergyType = type,
            PricePerUnit = price,
            ValidFrom = from,
            ValidTo = to,
            IsNightTariff = night
        };

    /// <summary>A meter and how much it uses: peak kWh per hour for electricity, per day for heating and water.</summary>
    private sealed record DemoMeter(MeterPoint Point, decimal Peak);

    /// <summary>Two buildings with their zones, plan and meter points.</summary>
    private List<DemoMeter> CreateSchool()
    {
        var main = new Building
        {
            Id = Guid.NewGuid(),
            Name = "Основна сграда",
            Address = "ул. „Училищна“ 1, София",
            TotalAreaSqM = 3200m,
            StudentCount = 412,
            Description = "Демо сграда: класни стаи, кабинети, библиотека, столова и котелно."
        };
        var gym = new Building
        {
            Id = Guid.NewGuid(),
            Name = "Физкултурен салон",
            Address = "ул. „Училищна“ 1А, София",
            TotalAreaSqM = 900m,
            StudentCount = 412,
            Description = "Демо сграда: голяма зала и съблекални."
        };
        _dbContext.Buildings.AddRange(main, gym);

        var meters = new List<DemoMeter>();
        Zone Room(Building building, string name, int floor, ZoneType type, decimal area, (int X, int Y, int W, int H)? plan = null)
        {
            var zone = new Zone
            {
                Id = Guid.NewGuid(),
                BuildingId = building.Id,
                Name = name,
                Floor = floor,
                AreaSqM = area,
                ZoneType = type,
                PlanX = plan?.X,
                PlanY = plan?.Y,
                PlanWidth = plan?.W,
                PlanHeight = plan?.H
            };
            _dbContext.Zones.Add(zone);
            return zone;
        }
        void Meter(Zone zone, string name, string serial, EnergyType type, decimal peak, bool active = true)
        {
            var point = new MeterPoint
            {
                Id = Guid.NewGuid(),
                ZoneId = zone.Id,
                Zone = zone,
                Name = name,
                SerialNumber = serial,
                EnergyType = type,
                IsActive = active
            };
            _dbContext.MeterPoints.Add(point);
            meters.Add(new DemoMeter(point, peak));
        }

        // Floor 2, as on the plan in the design.
        Meter(Room(main, "Каб. 201", 2, ZoneType.Classroom, 54m, (0, 0, 12, 12)), "Електромер – каб. 201", "DEMO-EL-201", EnergyType.Electricity, 2.2m);
        Meter(Room(main, "Каб. 202", 2, ZoneType.Classroom, 54m, (12, 0, 12, 12)), "Електромер – каб. 202", "DEMO-EL-202", EnergyType.Electricity, 2.6m);
        Meter(Room(main, "Каб. 203", 2, ZoneType.Laboratory, 56m, (24, 0, 12, 12)), "Електромер – каб. 203", "DEMO-EL-203", EnergyType.Electricity, 3.5m);
        Meter(Room(main, "Каб. 204", 2, ZoneType.ComputerLab, 64m, (36, 0, 15, 12)), "Електромер – компютърен кабинет", "DEMO-EL-204", EnergyType.Electricity, 8.5m);
        Meter(Room(main, "Каб. 205", 2, ZoneType.ComputerLab, 64m, (51, 0, 15, 12)), "Електромер – каб. 205", "DEMO-EL-205", EnergyType.Electricity, 4.0m);
        Room(main, "Коридор", 2, ZoneType.Corridor, 110m, (0, 12, 66, 6));
        Meter(Room(main, "Админ.", 2, ZoneType.Office, 48m, (0, 18, 17, 12)), "Електромер – администрация", "DEMO-EL-206A", EnergyType.Electricity, 3.0m);
        Room(main, "WC", 2, ZoneType.Other, 18m, (17, 18, 8, 12));
        Room(main, "Стълби", 2, ZoneType.Stairs, 20m, (25, 18, 8, 12));
        Meter(Room(main, "Каб. 206", 2, ZoneType.Classroom, 52m, (33, 18, 17, 12)), "Електромер – каб. 206", "DEMO-EL-206", EnergyType.Electricity, 2.3m);
        Meter(Room(main, "Учителска", 2, ZoneType.Office, 46m, (50, 18, 16, 12)), "Електромер – учителска", "DEMO-EL-207", EnergyType.Electricity, 1.9m);

        // Floor 1.
        Meter(Room(main, "Каб. 101", 1, ZoneType.Classroom, 54m, (0, 0, 14, 12)), "Електромер – каб. 101", "DEMO-EL-101", EnergyType.Electricity, 2.1m);
        Meter(Room(main, "Каб. 102", 1, ZoneType.Classroom, 54m, (14, 0, 14, 12)), "Електромер – каб. 102", "DEMO-EL-102", EnergyType.Electricity, 2.4m);
        Meter(Room(main, "Библиотека", 1, ZoneType.Library, 120m, (28, 0, 20, 12)), "Електромер – библиотека", "DEMO-EL-110", EnergyType.Electricity, 1.8m);
        var cafeteria = Room(main, "Столова", 1, ZoneType.Cafeteria, 180m, (48, 0, 18, 12));
        Meter(cafeteria, "Електромер – кухня", "DEMO-EL-001", EnergyType.Electricity, 5.5m);
        Meter(cafeteria, "Водомер – кухня", "DEMO-W-001", EnergyType.Water, 2.4m);
        var corridor1 = Room(main, "Коридор, ет. 1", 1, ZoneType.Corridor, 120m, (0, 12, 66, 6));
        Meter(corridor1, "Ел. табло – 1 ет.", "DEMO-EL-T1", EnergyType.Electricity, 3.2m);
        Meter(corridor1, "Водомер – 1 ет.", "DEMO-W-T1", EnergyType.Water, 3.6m);
        Room(main, "Фоайе", 1, ZoneType.Corridor, 70m, (0, 18, 20, 12));
        Room(main, "WC", 1, ZoneType.Other, 18m, (20, 18, 8, 12));
        Room(main, "Стълби", 1, ZoneType.Stairs, 20m, (28, 18, 8, 12));
        Meter(Room(main, "Мед. кабинет", 1, ZoneType.Office, 30m, (36, 18, 14, 12)), "Електромер – мед. кабинет", "DEMO-EL-120", EnergyType.Electricity, 1.2m);
        var office = Room(main, "Канцелария", 1, ZoneType.Office, 40m, (50, 18, 16, 12));
        Meter(office, "Електромер – канцелария", "DEMO-EL-121", EnergyType.Electricity, 1.6m);
        Meter(office, "Електромер – канцелария (стар)", "DEMO-EL-OLD", EnergyType.Electricity, 1.6m, active: false);

        // Basement.
        var boilerRoom = Room(main, "Котелно", -1, ZoneType.Other, 90m, (0, 0, 30, 18));
        Meter(boilerRoom, "Котел – мазе", "DEMO-H-001", EnergyType.Heating, 950m);
        Meter(boilerRoom, "Ел. табло – мазе", "DEMO-EL-B1", EnergyType.Electricity, 1.4m);
        Room(main, "Склад", -1, ZoneType.Other, 110m, (30, 0, 36, 18));
        Room(main, "Стълби", -1, ZoneType.Stairs, 20m, (0, 18, 8, 12));
        Room(main, "Архив", -1, ZoneType.Other, 160m, (8, 18, 58, 12));

        // The gym has no plan yet.
        var hall = Room(gym, "Голяма зала", 0, ZoneType.Gym, 600m);
        Meter(hall, "Електромер – голяма зала", "DEMO-EL-G01", EnergyType.Electricity, 6.0m);
        Meter(hall, "Топломер – салон", "DEMO-H-G01", EnergyType.Heating, 380m);
        Meter(hall, "Водомер – съблекални", "DEMO-W-G01", EnergyType.Water, 3.1m);

        return meters;
    }

    private void CreateReadings(ReadingBuilder builder, List<DemoMeter> meters)
    {
        var today = _timeProvider.GetLocalNow().Date;
        var firstDay = today.AddDays(-_options.Days);

        for (var day = firstDay; day < today; day = day.AddDays(1))
        {
            var schoolDay = IsSchoolDay(day);

            foreach (var (point, peak) in meters)
            {
                // The old office meter was replaced: it only has readings from the first two weeks.
                if (!point.IsActive && day >= firstDay.AddDays(14))
                {
                    continue;
                }

                switch (point.EnergyType)
                {
                    case EnergyType.Electricity:
                        for (var hour = 0; hour < 24; hour++)
                        {
                            var share = schoolDay ? SchoolDayProfile[hour] : StandbyShare;
                            builder.Add(point, day.AddHours(hour), builder.Vary(peak * share, 2));
                        }
                        break;
                    case EnergyType.Heating:
                        builder.Add(point, day.AddHours(6).AddMinutes(40), builder.Vary(schoolDay ? peak : peak * 0.6m, 1));
                        break;
                    case EnergyType.Water:
                        builder.Add(point, day.AddHours(16), builder.Vary(schoolDay ? peak : peak * 0.1m, 2));
                        break;
                }
            }
        }
    }

    /// <summary>
    /// Raises three readings well above their usual level and records an alert for each,
    /// with the baseline taken from the same meter at the same hour over the previous four weeks.
    /// </summary>
    private List<AnomalyAlert> CreateAlerts(ReadingBuilder builder, List<DemoMeter> meters)
    {
        var today = _timeProvider.GetLocalNow().Date;
        var lastSchoolDay = today.AddDays(-1);
        while (!IsSchoolDay(lastSchoolDay))
        {
            lastSchoolDay = lastSchoolDay.AddDays(-1);
        }

        var alerts = new List<AnomalyAlert>();
        MeterPoint Point(string serial) => meters.First(m => m.Point.SerialNumber == serial).Point;

        // The computer lab was left on: late in the evening it used more than during lessons.
        var lab = Point("DEMO-EL-204");
        alerts.Add(Raise(builder, lab, lastSchoolDay.AddHours(22), 2.42m, "Нощна консумация, вероятно включени компютри.", schoolHoursBaseline: true));
        Raise(builder, lab, lastSchoolDay.AddHours(23), 2.3m, description: null, schoolHoursBaseline: true);

        alerts.Add(Raise(builder, Point("DEMO-H-001"), PreviousSchoolDay(lastSchoolDay).AddHours(6).AddMinutes(40), 1.38m,
            "Над средното за последните 4 седмици."));
        alerts.Add(Raise(builder, Point("DEMO-EL-T1"), PreviousSchoolDay(PreviousSchoolDay(lastSchoolDay)).AddHours(14), 1.27m,
            "Над средното за последните 4 седмици."));

        return alerts.Where(a => a is not null).Select(a => a!).ToList();
    }

    /// <param name="schoolHoursBaseline">Compare with the meter's usual use during lessons instead of the same hour.</param>
    private static AnomalyAlert? Raise(
        ReadingBuilder builder, MeterPoint point, DateTime timestamp, decimal factor, string? description, bool schoolHoursBaseline = false)
    {
        var reading = builder.Readings.FirstOrDefault(r => r.MeterPointId == point.Id && r.Timestamp == timestamp);
        if (reading is null)
        {
            return null;
        }

        var baseline = builder.Readings
            .Where(r => r.MeterPointId == point.Id
                && (schoolHoursBaseline
                    ? r.Timestamp.Hour >= SchoolHours.FirstHour && r.Timestamp.Hour <= SchoolHours.LastHour
                    : r.Timestamp.TimeOfDay == timestamp.TimeOfDay)
                && r.Timestamp < timestamp.Date
                && r.Timestamp >= timestamp.Date.AddDays(-28)
                && IsSchoolDay(r.Timestamp.Date))
            .Select(r => r.Value)
            .DefaultIfEmpty(reading.Value)
            .Average();
        baseline = Math.Round(baseline, 4);

        builder.Replace(reading, Math.Round(baseline * factor, 2));
        if (description is null)
        {
            return null;
        }

        return new AnomalyAlert
        {
            Id = Guid.NewGuid(),
            DetectedOn = timestamp,
            MeterPointId = point.Id,
            ReadingId = reading.Id,
            MeasuredValue = reading.Value,
            ExpectedBaselineValue = baseline,
            DeviationPercentage = Math.Round((reading.Value - baseline) / baseline * 100m, 0),
            Description = description,
            IsResolved = false
        };
    }

    private static bool IsSchoolDay(DateTime day) => SchoolHours.IsSchoolDay(day);

    private static DateTime PreviousSchoolDay(DateTime day)
    {
        do
        {
            day = day.AddDays(-1);
        }
        while (!IsSchoolDay(day));
        return day;
    }

    /// <summary>Collects readings and prices each one by the tariff valid at its time.</summary>
    private sealed class ReadingBuilder(List<Tariff> tariffs, Guid recordedBy, Random random)
    {
        public List<Reading> Readings { get; } = [];

        /// <summary>Varies an amount by up to ±15 %.</summary>
        public decimal Vary(decimal amount, int decimals) =>
            Math.Round(amount * (decimal)(0.85 + random.NextDouble() * 0.3), decimals);

        public void Add(MeterPoint point, DateTime timestamp, decimal value)
        {
            var tariff = Select(point, timestamp);
            Readings.Add(new Reading
            {
                Id = Guid.NewGuid(),
                MeterPointId = point.Id,
                Timestamp = timestamp,
                Value = value,
                TariffId = tariff.Id,
                CalculatedCost = CostCalculator.Calculate(value, tariff.PricePerUnit),
                Source = ReadingSource.Manual,
                RecordedByUserId = recordedBy
            });
        }

        public void Replace(Reading reading, decimal value)
        {
            var tariff = tariffs.First(t => t.Id == reading.TariffId);
            reading.Value = value;
            reading.CalculatedCost = CostCalculator.Calculate(value, tariff.PricePerUnit);
        }

        private Tariff Select(MeterPoint point, DateTime timestamp) =>
            CostCalculator.SelectTariff(tariffs, point.EnergyType, timestamp)
            ?? throw new InvalidOperationException($"The demo has no tariff for {point.EnergyType} on {timestamp:d}.");
    }
}
