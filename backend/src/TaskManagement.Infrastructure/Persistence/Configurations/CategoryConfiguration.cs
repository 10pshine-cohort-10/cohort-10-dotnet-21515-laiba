using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Domain.Constants;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    /// <summary>
    /// Categories seeded by the migration. Ids are fixed so the seed data is stable across migrations.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, Guid> SeededCategories = new Dictionary<string, Guid>
    {
        ["Work"] = Guid.Parse("6b1f2c1e-0a4d-4c3e-9f2a-1d5e7b8c9a01"),
        ["Personal"] = Guid.Parse("6b1f2c1e-0a4d-4c3e-9f2a-1d5e7b8c9a02"),
        ["Study"] = Guid.Parse("6b1f2c1e-0a4d-4c3e-9f2a-1d5e7b8c9a03"),
        ["Other"] = Guid.Parse("6b1f2c1e-0a4d-4c3e-9f2a-1d5e7b8c9a04"),
    };

    public void Configure(EntityTypeBuilder<Category> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Categories");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(TaskConstraints.CategoryNameMaxLength);

        builder.HasIndex(c => c.Name)
            .IsUnique();

        builder.HasData(SeededCategories.Select(c => new Category(c.Value, c.Key)));
    }
}
