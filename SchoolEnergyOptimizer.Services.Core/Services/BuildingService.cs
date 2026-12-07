using Microsoft.EntityFrameworkCore;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Services;

public class BuildingService : IBuildingService
{
    private readonly ApplicationDbContext _dbContext;

    public BuildingService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<BuildingDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Buildings
            .AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new BuildingDto(b.Id, b.Name, b.Address, b.TotalAreaSqM, b.Description, b.Zones.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<BuildingDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Buildings
            .AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new BuildingDto(b.Id, b.Name, b.Address, b.TotalAreaSqM, b.Description, b.Zones.Count))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<BuildingDto> CreateAsync(BuildingInput input, CancellationToken cancellationToken = default)
    {
        var building = new Building { Id = Guid.NewGuid() };
        Apply(building, input);

        _dbContext.Buildings.Add(building);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ToDto(building, zoneCount: 0);
    }

    public async Task<BuildingDto?> UpdateAsync(Guid id, BuildingInput input, CancellationToken cancellationToken = default)
    {
        var building = await _dbContext.Buildings.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (building is null)
        {
            return null;
        }

        Apply(building, input);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var zoneCount = await _dbContext.Zones.CountAsync(z => z.BuildingId == id, cancellationToken);
        return ToDto(building, zoneCount);
    }

    public async Task<BuildingDeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var building = await _dbContext.Buildings.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (building is null)
        {
            return BuildingDeleteResult.NotFound;
        }

        if (await _dbContext.Zones.AnyAsync(z => z.BuildingId == id, cancellationToken))
        {
            return BuildingDeleteResult.HasZones;
        }

        _dbContext.Buildings.Remove(building);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return BuildingDeleteResult.Deleted;
    }

    private static void Apply(Building building, BuildingInput input)
    {
        building.Name = input.Name.Trim();
        building.Address = input.Address.Trim();
        building.TotalAreaSqM = input.TotalAreaSqM;
        building.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
    }

    private static BuildingDto ToDto(Building building, int zoneCount) =>
        new(building.Id, building.Name, building.Address, building.TotalAreaSqM, building.Description, zoneCount);
}
