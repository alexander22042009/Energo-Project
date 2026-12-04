namespace SchoolEnergyOptimizer.Services.Core.Models;

/// <summary>
/// The first administrator account (configuration section "SeedAdministrator").
/// The password is a secret: set it with user-secrets or an environment variable, never in appsettings.json.
/// </summary>
public class AdministratorSeedOptions
{
    public const string SectionName = "SeedAdministrator";

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FirstName { get; set; } = "Системен";

    public string LastName { get; set; } = "Администратор";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Password);
}
