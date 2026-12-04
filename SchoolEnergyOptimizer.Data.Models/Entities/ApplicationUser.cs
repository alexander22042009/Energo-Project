using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using SchoolEnergyOptimizer.Data.Models.Enums;

namespace SchoolEnergyOptimizer.Data.Models.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    public DateTime CreatedOn { get; set; }

    public AccountStatus Status { get; set; } = AccountStatus.Pending;

    /// <summary>The role the person asked for in the registration request.</summary>
    [MaxLength(50)]
    public string? RequestedRole { get; set; }

    /// <summary>When an administrator approved or rejected the request.</summary>
    public DateTime? ReviewedOn { get; set; }

    public ICollection<Reading> RecordedReadings { get; set; } = new List<Reading>();
}
