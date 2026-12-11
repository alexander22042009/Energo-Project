using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Services.Core;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Tests;

public sealed class AccountRequestServiceTests : IDisposable
{
    private const string Password = "Parola2026";

    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    public AccountRequestServiceTests()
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

        var roleManager = _scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        foreach (var role in RoleNames.All)
        {
            roleManager.CreateAsync(new ApplicationRole { Name = role }).GetAwaiter().GetResult();
        }
    }

    private IAuthService Auth => _scope.ServiceProvider.GetRequiredService<IAuthService>();

    private IAccountRequestService Requests => _scope.ServiceProvider.GetRequiredService<IAccountRequestService>();

    private async Task<Guid> RequestAsync(string email, string role = RoleNames.Operator)
    {
        var outcome = await Auth.RegisterAsync(new RegistrationRequest("Мария", "Петрова", email, Password, role));
        Assert.True(outcome.Succeeded);
        return (await Requests.GetPendingAsync()).Single(r => r.Email == email).Id;
    }

    [Fact]
    public async Task GetPending_ListsOnlyRequestsThatWait()
    {
        var first = await RequestAsync("first@school.bg", RoleNames.Analyst);
        var second = await RequestAsync("second@school.bg");
        await Requests.RejectAsync(second);

        var pending = await Requests.GetPendingAsync();

        var request = Assert.Single(pending);
        Assert.Equal(first, request.Id);
        Assert.Equal("Мария Петрова", request.FullName);
        Assert.Equal(RoleNames.Analyst, request.RequestedRole);
    }

    [Fact]
    public async Task Approve_GivesTheRole_AndLetsThePersonSignIn()
    {
        var id = await RequestAsync("approved@school.bg");

        Assert.Equal(ReviewResult.Done, await Requests.ApproveAsync(id, RoleNames.Director));

        var login = await Auth.LoginAsync("approved@school.bg", Password);
        Assert.True(login.Succeeded);
        Assert.Equal([RoleNames.Director], login.Result!.User.Roles);
    }

    [Fact]
    public async Task Reject_BlocksSignIn()
    {
        var id = await RequestAsync("rejected@school.bg");

        Assert.Equal(ReviewResult.Done, await Requests.RejectAsync(id));

        Assert.Equal(LoginFailure.Rejected, (await Auth.LoginAsync("rejected@school.bg", Password)).Failure);
    }

    [Fact]
    public async Task Approve_RefusesAdministratorRole_AndRequestsAlreadyReviewed()
    {
        var id = await RequestAsync("someone@school.bg");

        Assert.Equal(ReviewResult.InvalidRole, await Requests.ApproveAsync(id, RoleNames.Administrator));
        Assert.Equal(ReviewResult.Done, await Requests.ApproveAsync(id, RoleNames.Operator));
        Assert.Equal(ReviewResult.NotPending, await Requests.RejectAsync(id));
        Assert.Equal(ReviewResult.NotFound, await Requests.ApproveAsync(Guid.NewGuid(), RoleNames.Operator));
    }

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
    }
}
