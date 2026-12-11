using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Services;

public class AccountRequestService : IAccountRequestService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _timeProvider;

    public AccountRequestService(UserManager<ApplicationUser> userManager, TimeProvider timeProvider)
    {
        _userManager = userManager;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<AccountRequestDto>> GetPendingAsync(CancellationToken cancellationToken = default)
    {
        return await _userManager.Users
            .AsNoTracking()
            .Where(u => u.Status == AccountStatus.Pending)
            .OrderBy(u => u.CreatedOn)
            .Select(u => new AccountRequestDto(
                u.Id,
                u.Email ?? string.Empty,
                (u.FirstName + " " + u.LastName).Trim(),
                u.RequestedRole,
                DateTime.SpecifyKind(u.CreatedOn, DateTimeKind.Utc)))
            .ToListAsync(cancellationToken);
    }

    public async Task<ReviewResult> ApproveAsync(Guid userId, string role)
    {
        // The administrator may give a different role than the one asked for, but never Administrator.
        if (!AuthService.RequestableRoles.Contains(role))
        {
            return ReviewResult.InvalidRole;
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ReviewResult.NotFound;
        }

        if (user.Status != AccountStatus.Pending)
        {
            return ReviewResult.NotPending;
        }

        var roleResult = await _userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException($"Could not add role '{role}': {string.Join(", ", roleResult.Errors.Select(e => e.Code))}");
        }

        return await MarkReviewedAsync(user, AccountStatus.Approved);
    }

    public async Task<ReviewResult> RejectAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ReviewResult.NotFound;
        }

        if (user.Status != AccountStatus.Pending)
        {
            return ReviewResult.NotPending;
        }

        return await MarkReviewedAsync(user, AccountStatus.Rejected);
    }

    private async Task<ReviewResult> MarkReviewedAsync(ApplicationUser user, AccountStatus status)
    {
        user.Status = status;
        user.ReviewedOn = _timeProvider.GetUtcNow().UtcDateTime;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Could not update the account: {string.Join(", ", result.Errors.Select(e => e.Code))}");
        }

        return ReviewResult.Done;
    }
}
