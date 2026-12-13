using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Interfaces;

public interface IDashboardService
{
    /// <summary>The dashboard of one building; without an id, the building with the most zones.</summary>
    Task<DashboardDto> GetAsync(Guid? buildingId = null, CancellationToken cancellationToken = default);
}
