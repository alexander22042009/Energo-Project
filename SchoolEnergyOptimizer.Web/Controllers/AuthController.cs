using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;
using SchoolEnergyOptimizer.Services.Core.Services;

namespace SchoolEnergyOptimizer.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Checks the email and password and returns a JWT access token.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var outcome = await _authService.LoginAsync(request.Email, request.Password);

        if (!outcome.Succeeded)
        {
            var detail = outcome.Failure == LoginFailure.LockedOut
                ? "Акаунтът е временно заключен след няколко неуспешни опита. Опитайте отново след 5 минути."
                : "Невалиден имейл или парола.";

            return Problem(detail: detail, statusCode: StatusCodes.Status401Unauthorized, title: "Неуспешен вход");
        }

        var result = outcome.Result!;
        return Ok(new LoginResponse(result.AccessToken.Token, result.AccessToken.ExpiresAtUtc, result.User));
    }

    /// <summary>
    /// Returns the user that the access token belongs to.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(AuthenticatedUser), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<AuthenticatedUser> Me()
    {
        var id = Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var email = User.FindFirstValue(JwtRegisteredClaimNames.Email) ?? string.Empty;
        var name = User.FindFirstValue(JwtRegisteredClaimNames.Name) ?? string.Empty;
        var roles = User.FindAll(JwtTokenService.RoleClaimType).Select(c => c.Value).ToList();

        return Ok(new AuthenticatedUser(id, email, name, roles));
    }

    public class LoginRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public record LoginResponse(string Token, DateTime ExpiresAtUtc, AuthenticatedUser User);
}
