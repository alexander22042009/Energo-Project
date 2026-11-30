using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Interfaces;

public interface ITokenService
{
    AccessToken CreateToken(AuthenticatedUser user);
}
