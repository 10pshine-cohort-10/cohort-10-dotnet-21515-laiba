using TaskManagement.Domain.Constants;

namespace TaskManagement.Domain.Entities;

/// <summary>
/// A task category (e.g. Work, Personal). Categories are reference data seeded by the database migration.
/// </summary>
public sealed class Category
{
    public Category(Guid id, string name)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Category id is required.", nameof(id));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, TaskConstraints.CategoryNameMaxLength, nameof(name));

        Id = id;
        Name = name;
    }

    private Category()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;
}
