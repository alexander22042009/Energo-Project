using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Services;

public class MeterPointService : IMeterPointService
{
    private static readonly Expression<Func<MeterPoint, MeterPointDto>> ToDto = m => new MeterPointDto(
        m.Id,
        m.ZoneId,
        m.Zone.Name,
        m.Zone.BuildingId,
        m.Zone.Building.Name,
        m.Name,
        m.SerialNumber,
        m.EnergyType,
        m.IsActive,
        m.Readings.Count);

    private readonly ApplicationDbContext _dbContext;

    public MeterPointService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<MeterPointDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.MeterPoints
            .AsNoTracking()
            .OrderBy(m => m.Zone.Building.Name)
            .ThenBy(m => m.Zone.Name)
            .ThenBy(m => m.Name)
            .Select(ToDto)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MeterPointDto>?> GetByZoneAsync(Guid zoneId, CancellationToken cancellationToken = default)
    {
        if (!await _dbContext.Zones.AnyAsync(z => z.Id == zoneId, cancellationToken))
        {
            return null;
        }

        return await _dbContext.MeterPoints
            .AsNoTracking()
            .Where(m => m.ZoneId == zoneId)
            .OrderBy(m => m.Name)
            .Select(ToDto)
            .ToListAsync(cancellationToken);
    }

    public async Task<MeterPointDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.MeterPoints
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(ToDto)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<MeterPointSaveResult> CreateAsync(Guid zoneId, MeterPointInput input, CancellationToken cancellationToken = default)
    {
        if (!await _dbContext.Zones.AnyAsync(z => z.Id == zoneId, cancellationToken))
        {
            return MeterPointSaveResult.Fail(MeterPointSaveError.NotFound);
        }

        if (await IsSerialTakenAsync(input.SerialNumber, exceptId: null, cancellationToken))
        {
            return MeterPointSaveResult.Fail(MeterPointSaveError.DuplicateSerialNumber);
        }

        var meterPoint = new MeterPoint { Id = Guid.NewGuid(), ZoneId = zoneId };
        Apply(meterPoint, input);

        _dbContext.MeterPoints.Add(meterPoint);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MeterPointSaveResult.Success((await GetByIdAsync(meterPoint.Id, cancellationToken))!);
    }

    public async Task<MeterPointSaveResult> UpdateAsync(Guid id, MeterPointInput input, CancellationToken cancellationToken = default)
    {
        var meterPoint = await _dbContext.MeterPoints.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (meterPoint is null)
        {
            return MeterPointSaveResult.Fail(MeterPointSaveError.NotFound);
        }

        if (await IsSerialTakenAsync(input.SerialNumber, exceptId: id, cancellationToken))
        {
            return MeterPointSaveResult.Fail(MeterPointSaveError.DuplicateSerialNumber);
        }

        Apply(meterPoint, input);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MeterPointSaveResult.Success((await GetByIdAsync(id, cancellationToken))!);
    }

    public async Task<MeterPointDeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var meterPoint = await _dbContext.MeterPoints.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (meterPoint is null)
        {
            return MeterPointDeleteResult.NotFound;
        }

        if (await _dbContext.Readings.AnyAsync(r => r.MeterPointId == id, cancellationToken))
        {
            return MeterPointDeleteResult.HasReadings;
        }

        _dbContext.MeterPoints.Remove(meterPoint);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MeterPointDeleteResult.Deleted;
    }

    private Task<bool> IsSerialTakenAsync(string serialNumber, Guid? exceptId, CancellationToken cancellationToken)
    {
        var serial = serialNumber.Trim();
        return _dbContext.MeterPoints.AnyAsync(m => m.SerialNumber == serial && m.Id != exceptId, cancellationToken);
    }

    private static void Apply(MeterPoint meterPoint, MeterPointInput input)
    {
        meterPoint.Name = input.Name.Trim();
        meterPoint.SerialNumber = input.SerialNumber.Trim();
        meterPoint.EnergyType = input.EnergyType;
        meterPoint.IsActive = input.IsActive;
    }
}
