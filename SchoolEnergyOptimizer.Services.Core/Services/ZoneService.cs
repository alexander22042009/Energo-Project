using Microsoft.EntityFrameworkCore;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Services;

public class ZoneService : IZoneService
{
    private readonly ApplicationDbContext _dbContext;

    public ZoneService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ZoneDto>?> GetByBuildingAsync(Guid buildingId, CancellationToken cancellationToken = default)
    {
        if (!await _dbContext.Buildings.AnyAsync(b => b.Id == buildingId, cancellationToken))
        {
            return null;
        }

        return await _dbContext.Zones
            .AsNoTracking()
            .Where(z => z.BuildingId == buildingId)
            .OrderBy(z => z.Floor)
            .ThenBy(z => z.Name)
            .Select(z => new ZoneDto(z.Id, z.BuildingId, z.Name, z.Floor, z.AreaSqM, z.ZoneType, z.MeterPoints.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<ZoneDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Zones
            .AsNoTracking()
            .Where(z => z.Id == id)
            .Select(z => new ZoneDto(z.Id, z.BuildingId, z.Name, z.Floor, z.AreaSqM, z.ZoneType, z.MeterPoints.Count))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ZoneDto?> CreateAsync(Guid buildingId, ZoneInput input, CancellationToken cancellationToken = default)
    {
        if (!await _dbContext.Buildings.AnyAsync(b => b.Id == buildingId, cancellationToken))
        {
            return null;
        }

        var zone = new Zone { Id = Guid.NewGuid(), BuildingId = buildingId };
        Apply(zone, input);

        _dbContext.Zones.Add(zone);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ToDto(zone, meterPointCount: 0);
    }

    public async Task<ZoneDto?> UpdateAsync(Guid id, ZoneInput input, CancellationToken cancellationToken = default)
    {
        var zone = await _dbContext.Zones.FirstOrDefaultAsync(z => z.Id == id, cancellationToken);
        if (zone is null)
        {
            return null;
        }

        Apply(zone, input);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var meterPointCount = await _dbContext.MeterPoints.CountAsync(m => m.ZoneId == id, cancellationToken);
        return ToDto(zone, meterPointCount);
    }

    public async Task<ZoneDeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var zone = await _dbContext.Zones.FirstOrDefaultAsync(z => z.Id == id, cancellationToken);
        if (zone is null)
        {
            return ZoneDeleteResult.NotFound;
        }

        if (await _dbContext.MeterPoints.AnyAsync(m => m.ZoneId == id, cancellationToken))
        {
            return ZoneDeleteResult.HasMeterPoints;
        }

        _dbContext.Zones.Remove(zone);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ZoneDeleteResult.Deleted;
    }

    private static void Apply(Zone zone, ZoneInput input)
    {
        zone.Name = input.Name.Trim();
        zone.Floor = input.Floor;
        zone.AreaSqM = input.AreaSqM;
        zone.ZoneType = input.ZoneType;
    }

    private static ZoneDto ToDto(Zone zone, int meterPointCount) =>
        new(zone.Id, zone.BuildingId, zone.Name, zone.Floor, zone.AreaSqM, zone.ZoneType, meterPointCount);
}
