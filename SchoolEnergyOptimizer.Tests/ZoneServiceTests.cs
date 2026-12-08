using Microsoft.EntityFrameworkCore;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Models;
using SchoolEnergyOptimizer.Services.Core.Services;

namespace SchoolEnergyOptimizer.Tests;

public sealed class ZoneServiceTests : IDisposable
{
    private readonly ApplicationDbContext _db;
    private readonly ZoneService _service;
    private readonly Guid _buildingId = Guid.NewGuid();

    public ZoneServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);
        _db.Buildings.Add(new Building { Id = _buildingId, Name = "Основна сграда", Address = "ул. 1" });
        _db.SaveChanges();
        _service = new ZoneService(_db);
    }

    private static ZoneInput Input(string name = "Кабинет 101", int floor = 1) =>
        new($"  {name}  ", floor, 54.5m, ZoneType.Classroom);

    [Fact]
    public async Task Create_TrimsNameAndLinksZoneToBuilding()
    {
        var created = await _service.CreateAsync(_buildingId, Input());

        Assert.NotNull(created);
        Assert.Equal("Кабинет 101", created.Name);
        Assert.Equal(_buildingId, created.BuildingId);
        Assert.Equal(ZoneType.Classroom, created.ZoneType);
        Assert.Equal(0, created.MeterPointCount);
    }

    [Fact]
    public async Task Create_ReturnsNullForUnknownBuilding()
    {
        Assert.Null(await _service.CreateAsync(Guid.NewGuid(), Input()));
        Assert.Empty(_db.Zones);
    }

    [Fact]
    public async Task GetByBuilding_OrdersByFloorThenName_AndReturnsNullForUnknownBuilding()
    {
        await _service.CreateAsync(_buildingId, Input("Физкултурен салон", floor: 0));
        await _service.CreateAsync(_buildingId, Input("Кабинет 202", floor: 2));
        await _service.CreateAsync(_buildingId, Input("Кабинет 201", floor: 2));

        var zones = await _service.GetByBuildingAsync(_buildingId);

        Assert.Equal(["Физкултурен салон", "Кабинет 201", "Кабинет 202"], zones!.Select(z => z.Name));
        Assert.Null(await _service.GetByBuildingAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Update_ChangesFields_AndReturnsNullForUnknownZone()
    {
        var created = await _service.CreateAsync(_buildingId, Input());

        var updated = await _service.UpdateAsync(created!.Id, new ZoneInput("Компютърен кабинет", 3, 60, ZoneType.ComputerLab));

        Assert.Equal("Компютърен кабинет", updated!.Name);
        Assert.Equal(3, updated.Floor);
        Assert.Equal(ZoneType.ComputerLab, updated.ZoneType);
        Assert.Null(await _service.UpdateAsync(Guid.NewGuid(), Input()));
    }

    [Fact]
    public async Task Delete_RemovesZoneWithoutMeterPoints()
    {
        var created = await _service.CreateAsync(_buildingId, Input());

        Assert.Equal(ZoneDeleteResult.Deleted, await _service.DeleteAsync(created!.Id));
        Assert.Null(await _service.GetByIdAsync(created.Id));
    }

    [Fact]
    public async Task Delete_KeepsZoneThatHasMeterPoints()
    {
        var created = await _service.CreateAsync(_buildingId, Input());
        _db.MeterPoints.Add(new MeterPoint { Id = Guid.NewGuid(), Name = "Ел. табло", SerialNumber = "EM-1", ZoneId = created!.Id });
        _db.SaveChanges();

        Assert.Equal(ZoneDeleteResult.HasMeterPoints, await _service.DeleteAsync(created.Id));
        Assert.Equal(1, (await _service.GetByIdAsync(created.Id))!.MeterPointCount);
    }

    [Fact]
    public async Task Delete_ReportsUnknownZone()
    {
        Assert.Equal(ZoneDeleteResult.NotFound, await _service.DeleteAsync(Guid.NewGuid()));
    }

    public void Dispose() => _db.Dispose();
}
