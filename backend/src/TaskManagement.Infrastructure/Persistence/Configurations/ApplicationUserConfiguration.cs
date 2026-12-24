using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.Infrastructure.Persistence.Converters;

namespace TaskManagement.Infrastructure.Persistence.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Property(u => u.Name)
            .IsRequired()
            .HasMaxLength(UserConstraints.NameMaxLength);

        builder.Property(u => u.Bio)
            .HasMaxLength(UserConstraints.BioMaxLength);

        builder.Property(u => u.AvatarFileName)
            .HasMaxLength(UserConstraints.AvatarFileNameMaxLength);

        builder.Property(u => u.CreatedAtUtc)
            .HasConversion<UtcDateTimeConverter>();

        // Identity's default email index is not unique; make the database reject duplicate
        // emails as well, so concurrent registrations cannot both succeed.
        builder.HasIndex(u => u.NormalizedEmail)
            .IsUnique();
    }
}
