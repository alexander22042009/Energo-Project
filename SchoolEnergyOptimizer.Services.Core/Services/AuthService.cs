using Microsoft.AspNetCore.Identity;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;

    public AuthService(UserManager<ApplicationUser> userManager, ITokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    public async Task<LoginOutcome> LoginAsync(string email, string password)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return LoginOutcome.Fail(LoginFailure.InvalidCredentials);
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return LoginOutcome.Fail(LoginFailure.LockedOut);
        }

        if (!await _userManager.CheckPasswordAsync(user, password))
        {
            await _userManager.AccessFailedAsync(user);
            return LoginOutcome.Fail(LoginFailure.InvalidCredentials);
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        var authenticatedUser = new AuthenticatedUser(
            user.Id,
            user.Email ?? email,
            $"{user.FirstName} {user.LastName}".Trim(),
            roles.ToList());

        return LoginOutcome.Success(new LoginResult(_tokenService.CreateToken(authenticatedUser), authenticatedUser));
    }
}
