using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolEnergyOptimizer.Data;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;
using SchoolEnergyOptimizer.Services.Core.Services;

namespace SchoolEnergyOptimizer.Services.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddSchoolEnergyOptimizer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddSchoolEnergyOptimizerIdentity();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<AdministratorSeedOptions>(configuration.GetSection(AdministratorSeedOptions.SectionName));
        services.AddScoped<IAdministratorSeeder, AdministratorSeeder>();
        services.Configure<DemoDataOptions>(configuration.GetSection(DemoDataOptions.SectionName));
        services.AddScoped<IDemoDataSeeder, DemoDataSeeder>();

        services.AddScoped<IBuildingService, BuildingService>();
        services.AddScoped<IZoneService, ZoneService>();
        services.AddScoped<IMeterPointService, MeterPointService>();
        services.AddScoped<IReadingService, ReadingService>();
        services.AddScoped<IDashboardService, DashboardService>();

        return services;
    }

    /// <summary>
    /// Identity with the project's password and lockout rules, plus the account services.
    /// Expects ApplicationDbContext to be registered already.
    /// </summary>
    public static IServiceCollection AddSchoolEnergyOptimizerIdentity(this IServiceCollection services)
    {
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<ApplicationRole>()
            .AddErrorDescriber<BulgarianIdentityErrorDescriber>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountRequestService, AccountRequestService>();

        return services;
    }
}
