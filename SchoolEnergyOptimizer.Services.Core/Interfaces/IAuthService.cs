using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Interfaces;

public interface IAuthService
{
    Task<LoginOutcome> LoginAsync(string email, string password);
}
