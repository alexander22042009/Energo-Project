using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Interfaces;

public interface IMeterPointService
{
    /// <returns>Every meter point in the school, by building, zone and name.</returns>
    Task<IReadOnlyList<MeterPointDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <returns>The meter points of the zone, or null if the zone does not exist.</returns>
    Task<IReadOnlyList<MeterPointDto>?> GetByZoneAsync(Guid zoneId, CancellationToken cancellationToken = default);

    Task<MeterPointDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Adds a meter point to a zone. Serial numbers must be unique in the whole school.</summary>
    Task<MeterPointSaveResult> CreateAsync(Guid zoneId, MeterPointInput input, CancellationToken cancellationToken = default);

    Task<MeterPointSaveResult> UpdateAsync(Guid id, MeterPointInput input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a meter point without readings. A point with readings can only be marked inactive, so its history stays.
    /// </summary>
    Task<MeterPointDeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
