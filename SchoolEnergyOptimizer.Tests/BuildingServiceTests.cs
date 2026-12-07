using Microsoft.EntityFrameworkCore;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Models;
using SchoolEnergyOptimizer.Services.Core.Services;

namespace SchoolEnergyOptimizer.Tests;

public sealed class BuildingServiceTests : IDisposable
{
    private readonly ApplicationDbContext _db;
    private readonly BuildingService _service;

    public BuildingServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);
        _service = new BuildingService(_db);
    }

    private static BuildingInput Input(string name = "Основна сграда") =>
        new(name, "  ул. „Училищна“ 1, София  ", 2400.5m, "  ");

    [Fact]
    public async Task Create_TrimsTextAndDropsEmptyDescription()
    {
        var created = await _service.CreateAsync(Input());

        Assert.Equal("ул. „Училищна“ 1, София", created.Address);
        Assert.Null(created.Description);
        Assert.Equal(0, created.ZoneCount);
        Assert.NotNull(await _db.Buildings.FindAsync(created.Id));
    }

    [Fact]
    public async Task GetAll_ReturnsBuildingsByNameWithZoneCount()
    {
        var b = await _service.CreateAsync(Input("Б корпус"));
        await _service.CreateAsync(Input("А корпус"));
        AddZone(b.Id);

        var all = await _service.GetAllAsync();

        Assert.Equal(["А корпус", "Б корпус"], all.Select(x => x.Name));
        Assert.Equal(1, all.Single(x => x.Id == b.Id).ZoneCount);
    }

    [Fact]
    public async Task Update_ChangesFields_AndReturnsNullForUnknownBuilding()
    {
        var created = await _service.CreateAsync(Input());

        var updated = await _service.UpdateAsync(created.Id, new BuildingInput("Нов корпус", "ул. 2", 100, "Спортна зала"));
        var missing = await _service.UpdateAsync(Guid.NewGuid(), Input());

        Assert.Equal("Нов корпус", updated!.Name);
        Assert.Equal("Спортна зала", updated.Description);
        Assert.Null(missing);
    }

    [Fact]
    public async Task Delete_RemovesEmptyBuilding()
    {
        var created = await _service.CreateAsync(Input());

        Assert.Equal(BuildingDeleteResult.Deleted, await _service.DeleteAsync(created.Id));
        Assert.Null(await _service.GetByIdAsync(created.Id));
    }

    [Fact]
    public async Task Delete_KeepsBuildingThatHasZones()
    {
        var created = await _service.CreateAsync(Input());
        AddZone(created.Id);

        Assert.Equal(BuildingDeleteResult.HasZones, await _service.DeleteAsync(created.Id));
        Assert.NotNull(await _service.GetByIdAsync(created.Id));
    }

    [Fact]
    public async Task Delete_ReportsUnknownBuilding()
    {
        Assert.Equal(BuildingDeleteResult.NotFound, await _service.DeleteAsync(Guid.NewGuid()));
    }

    private void AddZone(Guid buildingId)
    {
        _db.Zones.Add(new Zone { Id = Guid.NewGuid(), Name = "Компютърен кабинет", BuildingId = buildingId, ZoneType = default(ZoneType) });
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();
}
