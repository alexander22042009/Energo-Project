namespace SchoolEnergyOptimizer.Services.Core.Models;

/// <summary>
/// Demo data for presenting the system (configuration section "DemoData").
/// It is switched on only in appsettings.Development.json.
/// </summary>
public class DemoDataOptions
{
    public const string SectionName = "DemoData";

    public bool Enabled { get; set; }

    /// <summary>How many days of readings to create, ending yesterday.</summary>
    public int Days { get; set; } = 45;
}
