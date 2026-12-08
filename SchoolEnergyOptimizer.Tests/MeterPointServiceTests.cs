using Microsoft.EntityFrameworkCore;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Models;
using SchoolEnergyOptimizer.Services.Core.Services;

namespace SchoolEnergyOptimizer.Tests;

public sealed class MeterPointServiceTests : IDisposable
{
    private readonly ApplicationDbContext _db;
    private readonly MeterPointService _service;
    private readonly Guid _zoneId = Guid.NewGuid();

    public MeterPointServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);
        var buildingId = Guid.NewGuid();
        _db.Buildings.Add(new Building { Id = buildingId, Name = "Основна сграда", Address = "ул. 1" });
        _db.Zones.Add(new Zone { Id = _zoneId, BuildingId = buildingId, Name = "Кабинет 204", ZoneType = ZoneType.ComputerLab });
        _db.SaveChanges();
        _service = new MeterPointService(_db);
    }

    private static MeterPointInput Input(string serial = "EM-001", string name = "Ел. табло") =>
        new($"  {name}  ", $" {serial} ", EnergyType.Electricity, IsActive: true);

    [Fact]
    public async Task Create_TrimsText_AndReturnsZoneAndBuildingNames()
    {
        var result = await _service.CreateAsync(_zoneId, Input());

        var created = Assert.IsType<MeterPointDto>(result.MeterPoint);
        Assert.Equal("Ел. табло", created.Name);
        Assert.Equal("EM-001", created.SerialNumber);
        Assert.Equal("Кабинет 204", created.ZoneName);
        Assert.Equal("Основна сграда", created.BuildingName);
        Assert.True(created.IsActive);
    }

    [Fact]
    public async Task Create_FailsForUnknownZone_AndDuplicateSerialNumber()
    {
        await _service.CreateAsync(_zoneId, Input());

        Assert.Equal(MeterPointSaveError.NotFound, (await _service.CreateAsync(Guid.NewGuid(), Input("EM-002"))).Error);
        Assert.Equal(MeterPointSaveError.DuplicateSerialNumber, (await _service.CreateAsync(_zoneId, Input("EM-001"))).Error);
        Assert.Single(_db.MeterPoints);
    }

    [Fact]
    public async Task Update_KeepsOwnSerialNumber_ButRefusesAnotherPointsSerial()
    {
        var first = (await _service.CreateAsync(_zoneId, Input("EM-001"))).MeterPoint!;
        await _service.CreateAsync(_zoneId, Input("EM-002"));

        var renamed = await _service.UpdateAsync(first.Id, new MeterPointInput("Нов водомер", "EM-001", EnergyType.Water, false));
        var clash = await _service.UpdateAsync(first.Id, Input("EM-002"));

        Assert.Equal("Нов водомер", renamed.MeterPoint!.Name);
        Assert.Equal(EnergyType.Water, renamed.MeterPoint.EnergyType);
        Assert.False(renamed.MeterPoint.IsActive);
        Assert.Equal(MeterPointSaveError.DuplicateSerialNumber, clash.Error);
        Assert.Equal(MeterPointSaveError.NotFound, (await _service.UpdateAsync(Guid.NewGuid(), Input("EM-009"))).Error);
    }

    [Fact]
    public async Task GetByZone_ReturnsNullForUnknownZone()
    {
        await _service.CreateAsync(_zoneId, Input());

        Assert.Single((await _service.GetByZoneAsync(_zoneId))!);
        Assert.Null(await _service.GetByZoneAsync(Guid.NewGuid()));
        Assert.Single(await _service.GetAllAsync());
    }

    [Fact]
    public async Task Delete_RemovesPointWithoutReadings_ButKeepsOneWithReadings()
    {
        var empty = (await _service.CreateAsync(_zoneId, Input("EM-001"))).MeterPoint!;
        var used = (await _service.CreateAsync(_zoneId, Input("EM-002"))).MeterPoint!;
        _db.Readings.Add(new Reading { Id = Guid.NewGuid(), MeterPointId = used.Id, Value = 10, Timestamp = DateTime.UtcNow });
        _db.SaveChanges();

        Assert.Equal(MeterPointDeleteResult.Deleted, await _service.DeleteAsync(empty.Id));
        Assert.Equal(MeterPointDeleteResult.HasReadings, await _service.DeleteAsync(used.Id));
        Assert.Equal(MeterPointDeleteResult.NotFound, await _service.DeleteAsync(Guid.NewGuid()));
    }

    public void Dispose() => _db.Dispose();
}
