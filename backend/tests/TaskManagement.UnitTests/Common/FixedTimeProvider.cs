namespace TaskManagement.UnitTests.Common;

/// <summary>
/// A clock frozen at a known instant, so time-dependent rules can be tested deterministically.
/// </summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
