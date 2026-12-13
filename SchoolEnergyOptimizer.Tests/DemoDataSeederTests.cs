using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Services.Core.Models;
using SchoolEnergyOptimizer.Services.Core.Services;

namespace SchoolEnergyOptimizer.Tests;

public sealed class DemoDataSeederTests : IDisposable
{
    private static readonly DateTime Today = new(2026, 12, 9);

    private readonly ApplicationDbContext _db;
    private readonly Guid _adminId = Guid.NewGuid();

    public DemoDataSeederTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);
    }

    private void AddAdministrator()
    {
        var roleId = Guid.NewGuid();
        _db.Roles.Add(new ApplicationRole { Id = roleId, Name = RoleNames.Administrator, NormalizedName = "ADMINISTRATOR" });
        _db.Users.Add(new ApplicationUser { Id = _adminId, FirstName = "Системен", LastName = "Администратор", Email = "a@test.local", UserName = "a@test.local" });
        _db.UserRoles.Add(new() { UserId = _adminId, RoleId = roleId });
        _db.SaveChanges();
    }

    private DemoDataSeeder Seeder(bool enabled = true) => new(
        _db,
        Options.Create(new DemoDataOptions { Enabled = enabled, Days = 14 }),
        new FixedTimeProvider(Today.AddHours(10)),
        NullLogger<DemoDataSeeder>.Instance);

    [Fact]
    public async Task Seed_CreatesASchoolWithReadingsPricedByTheValidTariff()
    {
        AddAdministrator();

        await Seeder().SeedAsync();

        Assert.Equal(2, await _db.Buildings.CountAsync());
        Assert.True(await _db.Zones.CountAsync() >= 5);
        Assert.Contains(await _db.MeterPoints.ToListAsync(), m => !m.IsActive);

        var readings = await _db.Readings.Include(r => r.Tariff).ToListAsync();
        Assert.NotEmpty(readings);
        Assert.All(readings, r =>
        {
            Assert.True(r.Timestamp < Today);
            Assert.True(r.Timestamp >= Today.AddDays(-14));
            Assert.Equal(_adminId, r.RecordedByUserId);
            Assert.True(CostCalculator.IsValidOn(r.Tariff, r.Timestamp));
            Assert.Equal(CostCalculator.Calculate(r.Value, r.Tariff.PricePerUnit), r.CalculatedCost);
        });
        Assert.Contains(readings, r => r.Tariff.IsNightTariff);

        var alerts = await _db.AnomalyAlerts.ToListAsync();
        Assert.Equal(3, alerts.Count);
        Assert.All(alerts, a => Assert.True(a.DeviationPercentage > 20m));
        Assert.Equal(412, (await _db.Buildings.SingleAsync(b => b.Name == "Основна сграда")).StudentCount);
        Assert.Contains(await _db.Zones.ToListAsync(), z => z.PlanWidth > 0 && z.Floor == 2);
    }

    [Fact]
    public async Task Seed_DoesNothing_WhenBuildingsExist()
    {
        AddAdministrator();
        _db.Buildings.Add(new Building { Id = Guid.NewGuid(), Name = "Моя сграда", Address = "ул. 1" });
        _db.SaveChanges();

        await Seeder().SeedAsync();

        Assert.Equal(1, await _db.Buildings.CountAsync());
        Assert.Empty(_db.Readings);
    }

    [Fact]
    public async Task Seed_DoesNothing_WhenSwitchedOffOrThereIsNoAdministrator()
    {
        await Seeder().SeedAsync();
        Assert.Empty(_db.Buildings);

        AddAdministrator();
        await Seeder(enabled: false).SeedAsync();
        Assert.Empty(_db.Buildings);
    }

    public void Dispose() => _db.Dispose();

    private sealed class FixedTimeProvider(DateTime localNow) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(localNow, TimeSpan.Zero);
    }
}
