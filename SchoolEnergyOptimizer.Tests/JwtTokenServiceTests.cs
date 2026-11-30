using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Options;
using SchoolEnergyOptimizer.Services.Core.Models;
using SchoolEnergyOptimizer.Services.Core.Services;

namespace SchoolEnergyOptimizer.Tests;

public class JwtTokenServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);

    private static JwtTokenService CreateService() => new(
        Options.Create(new JwtOptions
        {
            Issuer = "SchoolEnergyOptimizer",
            Audience = "SchoolEnergyOptimizer.Client",
            Key = "test-signing-key-that-is-long-enough-1234567890",
            ExpiresInMinutes = 60
        }),
        new FixedTimeProvider(Now));

    private static readonly AuthenticatedUser User = new(
        Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7"),
        "operator@school.bg",
        "Иван Петров",
        ["Operator", "Analyst"]);

    [Fact]
    public void CreateToken_ContainsUserIdentityAndRoles()
    {
        var accessToken = CreateService().CreateToken(User);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken.Token);

        Assert.Equal(User.Id.ToString(), jwt.Subject);
        Assert.Equal("operator@school.bg", jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("Иван Петров", jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Name).Value);
        Assert.Equal(
            ["Operator", "Analyst"],
            jwt.Claims.Where(c => c.Type == JwtTokenService.RoleClaimType).Select(c => c.Value));
    }

    [Fact]
    public void CreateToken_UsesConfiguredIssuerAudienceAndLifetime()
    {
        var accessToken = CreateService().CreateToken(User);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken.Token);

        Assert.Equal("SchoolEnergyOptimizer", jwt.Issuer);
        Assert.Contains("SchoolEnergyOptimizer.Client", jwt.Audiences);
        Assert.Equal(Now.UtcDateTime.AddMinutes(60), accessToken.ExpiresAtUtc);
        Assert.Equal(accessToken.ExpiresAtUtc, jwt.ValidTo);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
