using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Domain.Constants;
using TaskManagement.Domain.Entities;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.Infrastructure.Persistence.Converters;

namespace TaskManagement.Infrastructure.Persistence.Configurations;

public sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Tasks");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.Property(t => t.Title)
            .IsRequired()
            .HasMaxLength(TaskConstraints.TitleMaxLength);

        builder.Property(t => t.Description)
            .HasMaxLength(TaskConstraints.DescriptionMaxLength);

        // Enums are stored by name so the table stays readable and reordering the enum is safe.
        builder.Property(t => t.Status)
            .HasConversion<string>()
            .HasMaxLength(TaskConstraints.EnumMaxLength);

        builder.Property(t => t.Priority)
            .HasConversion<string>()
            .HasMaxLength(TaskConstraints.EnumMaxLength);

        // Saved as UTC; the converter keeps them marked as UTC when read back, so the API sends them with "Z".
        builder.Property(t => t.CreatedAtUtc)
            .HasConversion<UtcDateTimeConverter>();

        builder.Property(t => t.UpdatedAtUtc)
            .HasConversion<UtcDateTimeConverter>();

        // Who may change a task depends on its assignee, so every UPDATE and DELETE also checks that the assignee is
        // still the one that was read. A reassignment in between makes the save fail (DbUpdateConcurrencyException)
        // instead of letting a former assignee's change or a stale assignment through. No schema change.
        builder.Property(t => t.AssignedToUserId)
            .IsConcurrencyToken();

        // Foreign keys without navigation properties, so the Domain never references Identity types.
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(t => t.AssignedToUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(t => t.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => t.Status);
        builder.HasIndex(t => t.DueDate);
    }
}
