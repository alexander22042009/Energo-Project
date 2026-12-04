using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Services;

public class AdministratorSeeder : IAdministratorSeeder
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AdministratorSeedOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AdministratorSeeder> _logger;

    public AdministratorSeeder(
        UserManager<ApplicationUser> userManager,
        IOptions<AdministratorSeedOptions> options,
        TimeProvider timeProvider,
        ILogger<AdministratorSeeder> logger)
    {
        _userManager = userManager;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.IsConfigured)
        {
            _logger.LogWarning(
                "No administrator is seeded: set '{Section}:Email' and '{Section}:Password' in user-secrets.",
                AdministratorSeedOptions.SectionName,
                AdministratorSeedOptions.SectionName);
            return;
        }

        var existing = await _userManager.FindByEmailAsync(_options.Email);
        if (existing is not null)
        {
            if (!await _userManager.IsInRoleAsync(existing, RoleNames.Administrator))
            {
                EnsureSucceeded(await _userManager.AddToRoleAsync(existing, RoleNames.Administrator));
            }
            return;
        }

        var administrator = new ApplicationUser
        {
            UserName = _options.Email,
            Email = _options.Email,
            EmailConfirmed = true,
            FirstName = _options.FirstName,
            LastName = _options.LastName,
            CreatedOn = _timeProvider.GetUtcNow().UtcDateTime,
            Status = AccountStatus.Approved,
            ReviewedOn = _timeProvider.GetUtcNow().UtcDateTime
        };

        EnsureSucceeded(await _userManager.CreateAsync(administrator, _options.Password));
        EnsureSucceeded(await _userManager.AddToRoleAsync(administrator, RoleNames.Administrator));

        _logger.LogInformation("Seeded the administrator account {Email}.", _options.Email);
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Could not seed the administrator account: {errors}");
        }
    }
}
