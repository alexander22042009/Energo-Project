namespace SchoolEnergyOptimizer.Services.Core.Models;

/// <summary>A registration request that waits for an administrator.</summary>
public record AccountRequestDto(
    Guid Id,
    string Email,
    string FullName,
    string? RequestedRole,
    DateTime CreatedOn);

public enum ReviewResult
{
    Done,
    NotFound,
    NotPending,
    InvalidRole
}
