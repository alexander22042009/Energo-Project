using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Services.Core.Interfaces;

/// <summary>Lets an administrator review registration requests.</summary>
public interface IAccountRequestService
{
    /// <returns>Pending requests, oldest first.</returns>
    Task<IReadOnlyList<AccountRequestDto>> GetPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Approves a pending request and gives the account the chosen role.</summary>
    Task<ReviewResult> ApproveAsync(Guid userId, string role);

    /// <summary>Rejects a pending request. The person can no longer sign in with it.</summary>
    Task<ReviewResult> RejectAsync(Guid userId);
}
