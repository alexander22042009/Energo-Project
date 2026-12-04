using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;

namespace SchoolEnergyOptimizer.Data.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.CreatedOn)
            .IsRequired();

        // Accounts that existed before registration requests were added are treated as approved.
        builder.Property(u => u.Status)
            .IsRequired()
            .HasDefaultValue(AccountStatus.Approved)
            .HasSentinel((AccountStatus)0);

        builder.Property(u => u.RequestedRole)
            .HasMaxLength(50);

        builder.HasIndex(u => u.Status);
    }
}
