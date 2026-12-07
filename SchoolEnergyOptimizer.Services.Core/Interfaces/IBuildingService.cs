using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Interfaces;

public interface IBuildingService
{
    Task<IReadOnlyList<BuildingDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<BuildingDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BuildingDto> CreateAsync(BuildingInput input, CancellationToken cancellationToken = default);

    /// <returns>The updated building, or null if it does not exist.</returns>
    Task<BuildingDto?> UpdateAsync(Guid id, BuildingInput input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a building that has no zones. Buildings with zones are kept, so no readings are lost by accident.
    /// </summary>
    Task<BuildingDeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
