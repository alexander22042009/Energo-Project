namespace SchoolEnergyOptimizer.Data.Models.Enums;

/// <summary>
/// Where a registration request is: new accounts wait until an administrator approves or rejects them.
/// </summary>
public enum AccountStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}
