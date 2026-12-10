using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Interfaces;

public interface IReadingService
{
    Task<IReadOnlyList<ReadingDto>> GetAsync(ReadingFilter filter, CancellationToken cancellationToken = default);

    Task<ReadingDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Saves a reading and fills in its cost from the tariff valid at that time.</summary>
    Task<ReadingSaveResult> CreateAsync(ReadingInput input, Guid recordedByUserId, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
