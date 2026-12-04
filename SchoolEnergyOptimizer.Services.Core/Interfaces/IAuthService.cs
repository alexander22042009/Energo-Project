using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Interfaces;

public interface IAuthService
{
    Task<LoginOutcome> LoginAsync(string email, string password);

    /// <summary>
    /// Creates an account that waits for an administrator to approve it.
    /// </summary>
    Task<RegistrationOutcome> RegisterAsync(RegistrationRequest request);
}
