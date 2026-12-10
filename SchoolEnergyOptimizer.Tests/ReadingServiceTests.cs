using Microsoft.EntityFrameworkCore;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Models;
using SchoolEnergyOptimizer.Services.Core.Services;

namespace SchoolEnergyOptimizer.Tests;

public sealed class ReadingServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 7, 12, 0, 0);

    private readonly ApplicationDbContext _db;
    private readonly ReadingService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _activePointId = Guid.NewGuid();
    private readonly Guid _inactivePointId = Guid.NewGuid();
    private readonly Guid _waterPointId = Guid.NewGuid();

    public ReadingServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);

        var buildingId = Guid.NewGuid();
        var zoneId = Guid.NewGuid();
        _db.Users.Add(new ApplicationUser { Id = _userId, FirstName = "Иван", LastName = "Петров", Email = "op@test.local", UserName = "op@test.local" });
        _db.Buildings.Add(new Building { Id = buildingId, Name = "Основна сграда", Address = "ул. 1" });
        _db.Zones.Add(new Zone { Id = zoneId, BuildingId = buildingId, Name = "Кабинет 204", ZoneType = ZoneType.ComputerLab });
        _db.MeterPoints.AddRange(
            new MeterPoint { Id = _activePointId, ZoneId = zoneId, Name = "Ел. табло", SerialNumber = "EM-1", EnergyType = EnergyType.Electricity },
            new MeterPoint { Id = _inactivePointId, ZoneId = zoneId, Name = "Старо табло", SerialNumber = "EM-0", EnergyType = EnergyType.Electricity, IsActive = false },
            new MeterPoint { Id = _waterPointId, ZoneId = zoneId, Name = "Водомер", SerialNumber = "W-1", EnergyType = EnergyType.Water });
        _db.Tariffs.AddRange(
            new Tariff { Id = Guid.NewGuid(), Name = "Дневна", EnergyType = EnergyType.Electricity, PricePerUnit = 0.30m, ValidFrom = new DateTime(2026, 1, 1) },
            new Tariff { Id = Guid.NewGuid(), Name = "Нощна", EnergyType = EnergyType.Electricity, PricePerUnit = 0.15m, ValidFrom = new DateTime(2026, 1, 1), IsNightTariff = true });
        _db.SaveChanges();

        _service = new ReadingService(_db, new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task Create_CalculatesTheCostFromTheDayTariff()
    {
        var result = await _service.CreateAsync(new ReadingInput(_activePointId, Now.AddHours(-2), 100m), _userId);

        var reading = Assert.IsType<ReadingDto>(result.Reading);
        Assert.Equal(30.00m, reading.CalculatedCost);
        Assert.Equal("Дневна", reading.TariffName);
        Assert.Equal("Иван Петров", reading.RecordedBy);
        Assert.Equal("Кабинет 204", reading.ZoneName);
        Assert.Equal(ReadingSource.Manual, reading.Source);
    }

    [Fact]
    public async Task Create_UsesTheNightTariff_AtNight()
    {
        var result = await _service.CreateAsync(new ReadingInput(_activePointId, new DateTime(2026, 12, 6, 23, 15, 0), 100m), _userId);

        Assert.Equal(15.00m, result.Reading!.CalculatedCost);
        Assert.True(result.Reading.IsNightTariff);
    }

    [Fact]
    public async Task Create_IsRefused_ForUnknownOrInactivePointsFutureTimesAndMissingTariffs()
    {
        Assert.Equal(ReadingSaveError.MeterPointNotFound,
            (await _service.CreateAsync(new ReadingInput(Guid.NewGuid(), Now, 1m), _userId)).Error);
        Assert.Equal(ReadingSaveError.MeterPointInactive,
            (await _service.CreateAsync(new ReadingInput(_inactivePointId, Now, 1m), _userId)).Error);
        Assert.Equal(ReadingSaveError.TimestampInFuture,
            (await _service.CreateAsync(new ReadingInput(_activePointId, Now.AddHours(1), 1m), _userId)).Error);
        Assert.Equal(ReadingSaveError.NoTariff,
            (await _service.CreateAsync(new ReadingInput(_waterPointId, Now, 1m), _userId)).Error);
        Assert.Empty(_db.Readings);
    }

    [Fact]
    public async Task Get_FiltersByPointAndInclusivePeriod_NewestFirst()
    {
        await _service.CreateAsync(new ReadingInput(_activePointId, new DateTime(2026, 12, 1, 9, 0, 0), 1m), _userId);
        await _service.CreateAsync(new ReadingInput(_activePointId, new DateTime(2026, 12, 3, 18, 0, 0), 2m), _userId);
        await _service.CreateAsync(new ReadingInput(_activePointId, new DateTime(2026, 12, 5, 9, 0, 0), 3m), _userId);

        var all = await _service.GetAsync(new ReadingFilter(_activePointId, null, null));
        var period = await _service.GetAsync(new ReadingFilter(null, new DateTime(2026, 12, 2), new DateTime(2026, 12, 5)));
        var otherPoint = await _service.GetAsync(new ReadingFilter(_waterPointId, null, null));

        Assert.Equal([3m, 2m, 1m], all.Select(r => r.Value));
        Assert.Equal([3m, 2m], period.Select(r => r.Value));
        Assert.Empty(otherPoint);
    }

    [Fact]
    public async Task Delete_RemovesTheReading()
    {
        var created = (await _service.CreateAsync(new ReadingInput(_activePointId, Now, 5m), _userId)).Reading!;

        Assert.True(await _service.DeleteAsync(created.Id));
        Assert.False(await _service.DeleteAsync(created.Id));
        Assert.Empty(_db.Readings);
    }

    public void Dispose() => _db.Dispose();

    private sealed class FixedTimeProvider(DateTime localNow) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(localNow, TimeSpan.Zero);
    }
}
