using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Interfaces;

public interface IZoneService
{
    /// <returns>The zones of the building, or null if the building does not exist.</returns>
    Task<IReadOnlyList<ZoneDto>?> GetByBuildingAsync(Guid buildingId, CancellationToken cancellationToken = default);

    Task<ZoneDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <returns>The new zone, or null if the building does not exist.</returns>
    Task<ZoneDto?> CreateAsync(Guid buildingId, ZoneInput input, CancellationToken cancellationToken = default);

    /// <returns>The updated zone, or null if it does not exist.</returns>
    Task<ZoneDto?> UpdateAsync(Guid id, ZoneInput input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a zone that has no meter points, so no readings are lost by accident.
    /// </summary>
    Task<ZoneDeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
