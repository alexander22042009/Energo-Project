namespace SchoolEnergyOptimizer.Services.Core.Interfaces;

public interface IAdministratorSeeder
{
    /// <summary>
    /// Creates the configured administrator account if it does not exist yet.
    /// </summary>
    Task SeedAsync(CancellationToken cancellationToken = default);
}
