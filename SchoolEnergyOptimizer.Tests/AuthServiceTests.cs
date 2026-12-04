using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Tests;

public sealed class AuthServiceTests : IDisposable
{
    private const string Password = "Parola2026";

    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    public AuthServiceTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddSchoolEnergyOptimizerIdentity();
        services.AddSingleton(Options.Create(new JwtOptions
        {
            Issuer = "SchoolEnergyOptimizer",
            Audience = "SchoolEnergyOptimizer.Client",
            Key = "test-signing-key-that-is-long-enough-1234567890"
        }));

        _provider = services.BuildServiceProvider();
        _scope = _provider.CreateScope();
        _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();
    }

    private IAuthService Auth => _scope.ServiceProvider.GetRequiredService<IAuthService>();

    private UserManager<ApplicationUser> Users => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private static RegistrationRequest Request(string email = "ivan@school.bg", string role = RoleNames.Operator) =>
        new("Иван", "Петров", email, Password, role);

    [Fact]
    public async Task Register_CreatesPendingAccountWithoutRoles()
    {
        var outcome = await Auth.RegisterAsync(Request());

        Assert.True(outcome.Succeeded);
        var user = await Users.FindByEmailAsync("ivan@school.bg");
        Assert.NotNull(user);
        Assert.Equal(AccountStatus.Pending, user.Status);
        Assert.Equal(RoleNames.Operator, user.RequestedRole);
        Assert.Empty(await Users.GetRolesAsync(user));
    }

    [Fact]
    public async Task Register_RefusesAdministratorRole()
    {
        var outcome = await Auth.RegisterAsync(Request(role: RoleNames.Administrator));

        Assert.False(outcome.Succeeded);
        Assert.Null(await Users.FindByEmailAsync("ivan@school.bg"));
    }

    [Fact]
    public async Task Register_ReportsDuplicateEmailInBulgarian()
    {
        await Auth.RegisterAsync(Request());

        var outcome = await Auth.RegisterAsync(Request());

        Assert.False(outcome.Succeeded);
        Assert.Equal(["Вече има акаунт или заявка с този имейл."], outcome.Errors);
    }

    [Fact]
    public async Task Login_WhilePending_IsRefused()
    {
        await Auth.RegisterAsync(Request());

        var outcome = await Auth.LoginAsync("ivan@school.bg", Password);

        Assert.Equal(LoginFailure.PendingApproval, outcome.Failure);
    }

    [Fact]
    public async Task Login_WithWrongPassword_DoesNotRevealPendingStatus()
    {
        await Auth.RegisterAsync(Request());

        var outcome = await Auth.LoginAsync("ivan@school.bg", "WrongPass1");

        Assert.Equal(LoginFailure.InvalidCredentials, outcome.Failure);
    }

    [Fact]
    public async Task Login_WhenRejected_IsRefused()
    {
        await Auth.RegisterAsync(Request());
        var user = (await Users.FindByEmailAsync("ivan@school.bg"))!;
        user.Status = AccountStatus.Rejected;
        await Users.UpdateAsync(user);

        var outcome = await Auth.LoginAsync("ivan@school.bg", Password);

        Assert.Equal(LoginFailure.Rejected, outcome.Failure);
    }

    [Fact]
    public async Task Login_AfterApproval_ReturnsTokenWithRole()
    {
        await Auth.RegisterAsync(Request());
        var user = (await Users.FindByEmailAsync("ivan@school.bg"))!;
        user.Status = AccountStatus.Approved;
        await Users.UpdateAsync(user);
        await Users.AddToRoleAsync(user, RoleNames.Operator);

        var outcome = await Auth.LoginAsync("ivan@school.bg", Password);

        Assert.True(outcome.Succeeded);
        Assert.Equal("Иван Петров", outcome.Result!.User.FullName);
        Assert.Equal([RoleNames.Operator], outcome.Result.User.Roles);
        Assert.False(string.IsNullOrEmpty(outcome.Result.AccessToken.Token));
    }

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
    }
}
