using Microsoft.AspNetCore.Identity;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Services;

public class AuthService : IAuthService
{
    /// <summary>Roles a person may ask for. Administrators are never created through a request.</summary>
    public static readonly IReadOnlyList<string> RequestableRoles =
    [
        RoleNames.Operator,
        RoleNames.Analyst,
        RoleNames.Director
    ];

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly TimeProvider _timeProvider;

    public AuthService(UserManager<ApplicationUser> userManager, ITokenService tokenService, TimeProvider timeProvider)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _timeProvider = timeProvider;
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

        // The status is checked only after the password, so it is never revealed to someone without it.
        switch (user.Status)
        {
            case AccountStatus.Pending:
                return LoginOutcome.Fail(LoginFailure.PendingApproval);
            case AccountStatus.Rejected:
                return LoginOutcome.Fail(LoginFailure.Rejected);
        }

        var roles = await _userManager.GetRolesAsync(user);
        var authenticatedUser = new AuthenticatedUser(
            user.Id,
            user.Email ?? email,
            $"{user.FirstName} {user.LastName}".Trim(),
            roles.ToList());

        return LoginOutcome.Success(new LoginResult(_tokenService.CreateToken(authenticatedUser), authenticatedUser));
    }

    public async Task<RegistrationOutcome> RegisterAsync(RegistrationRequest request)
    {
        if (!RequestableRoles.Contains(request.RequestedRole))
        {
            return RegistrationOutcome.Fail("Невалидна роля. Може да се заяви Оператор, Анализатор или Ръководител.");
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            CreatedOn = _timeProvider.GetUtcNow().UtcDateTime,
            Status = AccountStatus.Pending,
            RequestedRole = request.RequestedRole
        };

        var result = await _userManager.CreateAsync(user, request.Password);

        return result.Succeeded
            ? RegistrationOutcome.Success()
            : RegistrationOutcome.Fail(result.Errors.Select(e => e.Description).Distinct().ToArray());
    }
}
