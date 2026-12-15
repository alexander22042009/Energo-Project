using Microsoft.EntityFrameworkCore;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Services;

namespace SchoolEnergyOptimizer.Tests;

public sealed class DashboardServiceTests : IDisposable
{
    // Thursday; the last school day before it is Wednesday 9 December.
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0);

    private readonly ApplicationDbContext _db;
    private readonly DashboardService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _tariffId = Guid.NewGuid();
    private readonly Guid _buildingId = Guid.NewGuid();
    private readonly Guid _labId = Guid.NewGuid();
    private readonly Guid _labPointId = Guid.NewGuid();
    private readonly Guid _boilerPointId = Guid.NewGuid();
    private readonly Guid _waterPointId = Guid.NewGuid();

    public DashboardServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);

        var stairsId = Guid.NewGuid();
        var basementId = Guid.NewGuid();
        _db.Users.Add(new ApplicationUser { Id = _userId, FirstName = "Иван", LastName = "Петров", Email = "op@test.local", UserName = "op@test.local" });
        _db.Buildings.Add(new Building { Id = _buildingId, Name = "Основна сграда", Address = "ул. 1", StudentCount = 100 });
        _db.Buildings.Add(new Building { Id = Guid.NewGuid(), Name = "Празна сграда", Address = "ул. 2" });
        _db.Zones.AddRange(
            new Zone { Id = _labId, BuildingId = _buildingId, Name = "Каб. 204", Floor = 2, ZoneType = ZoneType.ComputerLab, PlanX = 36, PlanY = 0, PlanWidth = 15, PlanHeight = 12 },
            new Zone { Id = stairsId, BuildingId = _buildingId, Name = "Стълби", Floor = 2, ZoneType = ZoneType.Stairs, PlanX = 25, PlanY = 18, PlanWidth = 8, PlanHeight = 12 },
            new Zone { Id = basementId, BuildingId = _buildingId, Name = "Котелно", Floor = -1, ZoneType = ZoneType.Other, PlanX = 0, PlanY = 0, PlanWidth = 30, PlanHeight = 18 },
            new Zone { Id = Guid.NewGuid(), BuildingId = _buildingId, Name = "Без план", Floor = 1, ZoneType = ZoneType.Other });
        _db.MeterPoints.AddRange(
            new MeterPoint { Id = _labPointId, ZoneId = _labId, Name = "Електромер – каб. 204", SerialNumber = "EM-1", EnergyType = EnergyType.Electricity },
            new MeterPoint { Id = _boilerPointId, ZoneId = basementId, Name = "Котел – мазе", SerialNumber = "H-1", EnergyType = EnergyType.Heating },
            new MeterPoint { Id = _waterPointId, ZoneId = basementId, Name = "Водомер", SerialNumber = "W-1", EnergyType = EnergyType.Water });
        _db.Tariffs.Add(new Tariff { Id = _tariffId, Name = "Тарифа", EnergyType = EnergyType.Electricity, PricePerUnit = 1m, ValidFrom = new DateTime(2026, 1, 1) });
        _db.SaveChanges();

        _service = new DashboardService(_db, new FixedTimeProvider(Now));
    }

    private Reading AddReading(Guid meterPointId, DateTime timestamp, decimal value, decimal cost = 0m)
    {
        var reading = new Reading
        {
            Id = Guid.NewGuid(),
            MeterPointId = meterPointId,
            Timestamp = timestamp,
            Value = value,
            CalculatedCost = cost,
            TariffId = _tariffId,
            RecordedByUserId = _userId
        };
        _db.Readings.Add(reading);
        return reading;
    }

    [Fact]
    public async Task Get_PicksTheBuildingWithMostZones_AndTotalsKwhCostAndShareOutsideSchool()
    {
        AddReading(_labPointId, new DateTime(2026, 12, 2, 10, 0, 0), 30m, 7.5m); // school time
        AddReading(_labPointId, new DateTime(2026, 12, 2, 21, 0, 0), 10m, 1.3m); // evening
        AddReading(_boilerPointId, new DateTime(2026, 12, 3, 6, 40, 0), 60m, 5.4m);
        AddReading(_waterPointId, new DateTime(2026, 12, 3, 16, 0, 0), 3m, 5.55m); // not kWh
        AddReading(_labPointId, new DateTime(2026, 11, 5, 10, 0, 0), 125m);
        AddReading(_labPointId, new DateTime(2026, 11, 20, 10, 0, 0), 500m); // after the 10th: not compared
        _db.SaveChanges();

        var dashboard = await _service.GetAsync();

        Assert.Equal(_buildingId, dashboard.BuildingId);
        Assert.Equal(100m, dashboard.MonthKwh);
        Assert.Equal(125m, dashboard.PreviousMonthKwhToDate);
        Assert.Equal(19.75m, dashboard.MonthCost);
        Assert.Equal(25, dashboard.OutsideSchoolPercent);
        Assert.Equal(1.0m, dashboard.KwhPerStudent);
        Assert.Equal(2, dashboard.Buildings.Count);
    }

    [Fact]
    public async Task Get_MarksUnusualHours_AndNotesTheNewestOpenAlerts()
    {
        // Four normal school days, then the lab is left on at 22:00 on Wednesday 9 December.
        foreach (var day in new[] { 2, 3, 4, 7 })
        {
            AddReading(_labPointId, new DateTime(2026, 12, day, 10, 0, 0), 4m);
            AddReading(_labPointId, new DateTime(2026, 12, day, 22, 0, 0), 0.5m);
        }
        AddReading(_labPointId, new DateTime(2026, 12, 9, 10, 0, 0), 4.2m);
        var night = AddReading(_labPointId, new DateTime(2026, 12, 9, 22, 0, 0), 9m);
        _db.AnomalyAlerts.AddRange(
            new AnomalyAlert { Id = Guid.NewGuid(), MeterPointId = _labPointId, ReadingId = night.Id, DetectedOn = night.Timestamp, DeviationPercentage = 142m, Description = "Нощна консумация." },
            new AnomalyAlert { Id = Guid.NewGuid(), MeterPointId = _boilerPointId, ReadingId = night.Id, DetectedOn = new DateTime(2026, 12, 8, 6, 40, 0), DeviationPercentage = 38m },
            new AnomalyAlert { Id = Guid.NewGuid(), MeterPointId = _boilerPointId, ReadingId = night.Id, DetectedOn = new DateTime(2026, 12, 1, 6, 40, 0), DeviationPercentage = 50m, IsResolved = true });
        _db.SaveChanges();

        var dashboard = await _service.GetAsync();

        var day9 = Assert.IsType<Services.Core.Models.SchoolDayDto>(dashboard.SchoolDay);
        Assert.Equal(new DateTime(2026, 12, 9), day9.Date);
        Assert.Equal(24, day9.Hours.Count);
        Assert.True(day9.Hours[10].IsSchoolTime);
        Assert.False(day9.Hours[10].IsAnomaly);
        Assert.True(day9.Hours[22].IsAnomaly);
        Assert.Empty(day9.Hours[10].Issues);
        var issue = Assert.Single(day9.Hours[22].Issues);
        Assert.Equal("Каб. 204", issue.Title);
        Assert.Equal(9m, issue.Kwh);
        Assert.Equal(0.5m, issue.UsualKwh);
        Assert.Equal(1700, issue.DeviationPercentage);
        Assert.Equal("Нощна консумация.", issue.Description);

        Assert.Equal(2, dashboard.OpenAlertCount);
        Assert.Equal(1, dashboard.CriticalAlertCount);
        Assert.Equal(["Каб. 204", "Котел – мазе"], dashboard.Notes.Select(n => n.Title));
        Assert.True(dashboard.Notes[0].IsCritical);

        Assert.Equal([2, -1], dashboard.Floors.Select(f => f.Floor));
        var lab = dashboard.Floors[0].Rooms.Single(r => r.Name == "Каб. 204");
        Assert.True(lab.HasCriticalAlert);
        Assert.Equal(31.2m, lab.Kwh);
        Assert.Null(dashboard.Floors[0].Rooms.Single(r => r.Name == "Стълби").Kwh);
    }

    [Fact]
    public async Task Get_UsesTheAlertBaseline_SoTheChartMatchesTheNotes()
    {
        // The alert compares the night with the lab's use during lessons, not with an ordinary night.
        foreach (var day in new[] { 2, 3, 4, 7 })
        {
            AddReading(_labPointId, new DateTime(2026, 12, day, 22, 0, 0), 0.5m);
            AddReading(_labPointId, new DateTime(2026, 12, day, 23, 0, 0), 0.5m);
        }
        var night = AddReading(_labPointId, new DateTime(2026, 12, 9, 22, 0, 0), 9m);
        AddReading(_labPointId, new DateTime(2026, 12, 9, 23, 0, 0), 7.44m);
        _db.AnomalyAlerts.Add(new AnomalyAlert
        {
            Id = Guid.NewGuid(),
            MeterPointId = _labPointId,
            ReadingId = night.Id,
            DetectedOn = night.Timestamp,
            MeasuredValue = 9m,
            ExpectedBaselineValue = 3.72m,
            DeviationPercentage = 142m,
            Description = "Нощна консумация."
        });
        _db.SaveChanges();

        var dashboard = await _service.GetAsync();

        var hours = Assert.IsType<Services.Core.Models.SchoolDayDto>(dashboard.SchoolDay).Hours;
        var alerted = Assert.Single(hours[22].Issues);
        Assert.Equal(3.72m, alerted.UsualKwh);
        Assert.Equal(dashboard.Notes.Single().DeviationPercentage, alerted.DeviationPercentage);

        // The next hour has no alert of its own, so it is measured against the same baseline.
        var nextHour = Assert.Single(hours[23].Issues);
        Assert.Equal(3.72m, nextHour.UsualKwh);
        Assert.Equal(100, nextHour.DeviationPercentage);
        Assert.Equal("Нощна консумация.", nextHour.Description);
    }

    [Fact]
    public async Task Get_IsEmpty_WithoutBuildings()
    {
        _db.Buildings.RemoveRange(_db.Buildings);
        _db.SaveChanges();

        var dashboard = await _service.GetAsync();

        Assert.Null(dashboard.BuildingId);
        Assert.Null(dashboard.SchoolDay);
        Assert.Empty(dashboard.Notes);
    }

    public void Dispose() => _db.Dispose();

    private sealed class FixedTimeProvider(DateTime localNow) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(localNow, TimeSpan.Zero);
    }
}
