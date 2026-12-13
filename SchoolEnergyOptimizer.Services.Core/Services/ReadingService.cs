using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Services;

public class ReadingService : IReadingService
{
    /// <summary>The list shows at most this many readings, newest first.</summary>
    public const int MaxListSize = 500;

    internal static readonly Expression<Func<Reading, ReadingDto>> ToDto = r => new ReadingDto(
        r.Id,
        r.MeterPointId,
        r.MeterPoint.Name,
        r.MeterPoint.Zone.Name,
        r.MeterPoint.Zone.Building.Name,
        r.MeterPoint.EnergyType,
        r.Timestamp,
        r.Value,
        r.CalculatedCost,
        r.TariffId,
        r.Tariff.Name,
        r.Tariff.PricePerUnit,
        r.Tariff.IsNightTariff,
        r.Source,
        r.RecordedByUser.FirstName + " " + r.RecordedByUser.LastName);

    private readonly ApplicationDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public ReadingService(ApplicationDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<ReadingDto>> GetAsync(ReadingFilter filter, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Readings.AsNoTracking();

        if (filter.MeterPointId is { } meterPointId)
        {
            query = query.Where(r => r.MeterPointId == meterPointId);
        }

        if (filter.From is { } from)
        {
            query = query.Where(r => r.Timestamp >= from.Date);
        }

        if (filter.To is { } to)
        {
            var end = to.Date.AddDays(1);
            query = query.Where(r => r.Timestamp < end);
        }

        return await query
            .OrderByDescending(r => r.Timestamp)
            .Take(MaxListSize)
            .Select(ToDto)
            .ToListAsync(cancellationToken);
    }

    public async Task<ReadingDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Readings
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(ToDto)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ReadingSaveResult> CreateAsync(ReadingInput input, Guid recordedByUserId, CancellationToken cancellationToken = default)
    {
        var meterPoint = await _dbContext.MeterPoints
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == input.MeterPointId, cancellationToken);
        if (meterPoint is null)
        {
            return ReadingSaveResult.Fail(ReadingSaveError.MeterPointNotFound);
        }

        if (!meterPoint.IsActive)
        {
            return ReadingSaveResult.Fail(ReadingSaveError.MeterPointInactive);
        }

        // Readings are entered in the school's local time.
        var timestamp = DateTime.SpecifyKind(
            input.Timestamp.Kind == DateTimeKind.Utc ? input.Timestamp.ToLocalTime() : input.Timestamp,
            DateTimeKind.Unspecified);
        if (timestamp > _timeProvider.GetLocalNow().DateTime)
        {
            return ReadingSaveResult.Fail(ReadingSaveError.TimestampInFuture);
        }

        var tariffs = await _dbContext.Tariffs
            .AsNoTracking()
            .Where(t => t.EnergyType == meterPoint.EnergyType)
            .ToListAsync(cancellationToken);
        var tariff = CostCalculator.SelectTariff(tariffs, meterPoint.EnergyType, timestamp);
        if (tariff is null)
        {
            return ReadingSaveResult.Fail(ReadingSaveError.NoTariff);
        }

        var reading = new Reading
        {
            Id = Guid.NewGuid(),
            MeterPointId = meterPoint.Id,
            Timestamp = timestamp,
            Value = input.Value,
            TariffId = tariff.Id,
            CalculatedCost = CostCalculator.Calculate(input.Value, tariff.PricePerUnit),
            Source = ReadingSource.Manual,
            RecordedByUserId = recordedByUserId
        };

        _dbContext.Readings.Add(reading);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ReadingSaveResult.Success((await GetByIdAsync(reading.Id, cancellationToken))!);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var reading = await _dbContext.Readings.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (reading is null)
        {
            return false;
        }

        // Alerts raised by this reading go with it.
        _dbContext.AnomalyAlerts.RemoveRange(_dbContext.AnomalyAlerts.Where(a => a.ReadingId == id));
        _dbContext.Readings.Remove(reading);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
