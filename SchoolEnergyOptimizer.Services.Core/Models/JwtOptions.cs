namespace SchoolEnergyOptimizer.Services.Core.Models;

/// <summary>
/// Settings for issuing and validating JWT access tokens (configuration section "Jwt").
/// The signing key is a secret: keep it in user-secrets or an environment variable, never in appsettings.json.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public const int MinimumKeyLength = 32;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public int ExpiresInMinutes { get; set; } = 480;
}
