using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TaskManagement.Infrastructure.Persistence.Converters;

/// <summary>
/// Marks <see cref="DateTime"/> values read from the database as UTC. A <c>datetime2</c> column stores no time
/// zone, so EF Core returns its values with <see cref="DateTimeKind.Unspecified"/> and they would be serialized
/// without the <c>Z</c> suffix. Every such value this application saves is already UTC, so the value is written
/// unchanged and only its kind is set when it is read; the stored data and the column type stay the same.
/// </summary>
public sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter()
        : base(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
    }
}
