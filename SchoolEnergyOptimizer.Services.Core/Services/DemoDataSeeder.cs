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
/// A made-up school for demonstrations. Readings follow the school week: more on weekdays and during the day,
/// little at night and on weekends, and one unusual weekend spike in the computer lab.
/// </summary>
public class DemoDataSeeder : IDemoDataSeeder
{
    /// <summary>Same seed every time, so the demo looks the same on every machine.</summary>
    private const int RandomSeed = 2026;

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
        var meterPoints = CreateSchool();
        var readings = CreateReadings(meterPoints, tariffs, administratorId.Value);

        _dbContext.Tariffs.AddRange(tariffs);
        _dbContext.Readings.AddRange(readings);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Seeded demo data: {MeterPoints} meter points, {Tariffs} tariffs and {Readings} readings.",
            meterPoints.Count,
            tariffs.Count,
            readings.Count);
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

    /// <summary>Two buildings with their zones and meter points. Returns the points, which reach the rest.</summary>
    private List<MeterPoint> CreateSchool()
    {
        var main = new Building
        {
            Id = Guid.NewGuid(),
            Name = "Основна сграда",
            Address = "ул. „Училищна“ 1, София",
            TotalAreaSqM = 3200m,
            Description = "Демо сграда: класни стаи, кабинети, библиотека и столова."
        };
        var gym = new Building
        {
            Id = Guid.NewGuid(),
            Name = "Физкултурен салон",
            Address = "ул. „Училищна“ 1А, София",
            TotalAreaSqM = 900m,
            Description = "Демо сграда: голяма зала и съблекални."
        };
        _dbContext.Buildings.AddRange(main, gym);

        var points = new List<MeterPoint>();
        Zone AddZone(Building building, string name, int floor, decimal area, ZoneType type)
        {
            var zone = new Zone { Id = Guid.NewGuid(), BuildingId = building.Id, Name = name, Floor = floor, AreaSqM = area, ZoneType = type };
            _dbContext.Zones.Add(zone);
            return zone;
        }
        void AddPoint(Zone zone, string name, string serial, EnergyType type, bool active = true)
        {
            var point = new MeterPoint { Id = Guid.NewGuid(), ZoneId = zone.Id, Zone = zone, Name = name, SerialNumber = serial, EnergyType = type, IsActive = active };
            _dbContext.MeterPoints.Add(point);
            points.Add(point);
        }

        var room101 = AddZone(main, "Кабинет 101", 1, 56m, ZoneType.Classroom);
        var lab204 = AddZone(main, "Компютърен кабинет 204", 2, 64m, ZoneType.ComputerLab);
        var chemistry = AddZone(main, "Химически кабинет", 3, 58m, ZoneType.Laboratory);
        var library = AddZone(main, "Библиотека", 1, 120m, ZoneType.Library);
        var cafeteria = AddZone(main, "Столова", 0, 180m, ZoneType.Cafeteria);
        var office = AddZone(main, "Канцелария", 1, 40m, ZoneType.Office);
        var basement = AddZone(main, "Котелно и мазе", -1, 90m, ZoneType.Other);
        var hall = AddZone(gym, "Голяма зала", 0, 600m, ZoneType.Gym);

        AddPoint(room101, "Електромер – кабинет 101", "DEMO-EL-101", EnergyType.Electricity);
        AddPoint(lab204, "Електромер – компютърен кабинет", "DEMO-EL-204", EnergyType.Electricity);
        AddPoint(chemistry, "Електромер – лаборатория", "DEMO-EL-301", EnergyType.Electricity);
        AddPoint(library, "Електромер – библиотека", "DEMO-EL-110", EnergyType.Electricity);
        AddPoint(cafeteria, "Електромер – кухня", "DEMO-EL-001", EnergyType.Electricity);
        AddPoint(cafeteria, "Водомер – кухня", "DEMO-W-001", EnergyType.Water);
        AddPoint(office, "Електромер – канцелария (стар)", "DEMO-EL-OLD", EnergyType.Electricity, active: false);
        AddPoint(basement, "Топломер – основна сграда", "DEMO-H-001", EnergyType.Heating);
        AddPoint(hall, "Електромер – голяма зала", "DEMO-EL-G01", EnergyType.Electricity);
        AddPoint(hall, "Топломер – салон", "DEMO-H-G01", EnergyType.Heating);
        AddPoint(hall, "Водомер – съблекални", "DEMO-W-G01", EnergyType.Water);

        return points;
    }

    private List<Reading> CreateReadings(List<MeterPoint> points, List<Tariff> tariffs, Guid recordedBy)
    {
        var random = new Random(RandomSeed);
        var today = _timeProvider.GetLocalNow().Date;
        var readings = new List<Reading>();

        void Add(MeterPoint point, DateTime timestamp, decimal value)
        {
            var tariff = CostCalculator.SelectTariff(tariffs, point.EnergyType, timestamp)
                ?? throw new InvalidOperationException($"The demo has no tariff for {point.EnergyType} on {timestamp:d}.");
            readings.Add(new Reading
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

        // Varies a daily amount by up to ±15 %.
        decimal Vary(decimal amount) => Math.Round(amount * (decimal)(0.85 + random.NextDouble() * 0.3), 1);

        for (var day = today.AddDays(-_options.Days); day < today; day = day.AddDays(1))
        {
            var schoolDay = day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

            foreach (var point in points)
            {
                // The old office meter was replaced: it only has readings from the first two weeks.
                if (!point.IsActive && day >= today.AddDays(-_options.Days + 14))
                {
                    continue;
                }

                switch (point.EnergyType)
                {
                    case EnergyType.Electricity:
                        var (dayUse, nightUse) = DailyElectricity(point.Zone.ZoneType);
                        // Day use is read at the end of the school day, night use early in the morning.
                        Add(point, day.AddHours(17), Vary(schoolDay ? dayUse : dayUse * 0.15m));
                        Add(point, day.AddHours(5).AddMinutes(30), Vary(nightUse));
                        break;
                    case EnergyType.Heating:
                        var heat = point.Zone.ZoneType == ZoneType.Gym ? 380m : 950m;
                        Add(point, day.AddHours(7), Vary(schoolDay ? heat : heat * 0.6m));
                        break;
                    case EnergyType.Water:
                        var water = point.Zone.ZoneType == ZoneType.Cafeteria ? 2.4m : 3.1m;
                        Add(point, day.AddHours(16), Vary(schoolDay ? water : water * 0.1m));
                        break;
                }
            }
        }

        // An unusual weekend: the computer lab was left on. Anomaly detection should catch it.
        var lastSaturday = today.AddDays(-1);
        while (lastSaturday.DayOfWeek != DayOfWeek.Saturday)
        {
            lastSaturday = lastSaturday.AddDays(-1);
        }
        var lab = points.First(p => p.SerialNumber == "DEMO-EL-204");
        var spike = readings.FirstOrDefault(r => r.MeterPointId == lab.Id && r.Timestamp == lastSaturday.AddHours(17));
        if (spike is not null)
        {
            readings.Remove(spike);
            Add(lab, spike.Timestamp, 96.0m);
        }

        return readings;
    }

    /// <summary>Usual kWh on a school day and at night for each kind of room.</summary>
    private static (decimal Day, decimal Night) DailyElectricity(ZoneType type) => type switch
    {
        ZoneType.ComputerLab => (42m, 4m),
        ZoneType.Laboratory => (18m, 1.5m),
        ZoneType.Library => (14m, 1m),
        ZoneType.Cafeteria => (55m, 6m),
        ZoneType.Gym => (36m, 2m),
        ZoneType.Office => (9m, 0.8m),
        _ => (8m, 0.5m)
    };
}
