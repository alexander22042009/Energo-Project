namespace SchoolEnergyOptimizer.Services.Core.Interfaces;

public interface IDemoDataSeeder
{
    /// <summary>
    /// Fills an empty database with a demo school: buildings, zones, meter points, tariffs and readings.
    /// Does nothing when it is switched off or when buildings already exist.
    /// </summary>
    Task SeedAsync(CancellationToken cancellationToken = default);
}
