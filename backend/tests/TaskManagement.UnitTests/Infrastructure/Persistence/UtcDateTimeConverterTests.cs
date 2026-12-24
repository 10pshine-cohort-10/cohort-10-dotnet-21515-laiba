using System.Linq.Expressions;
using FluentAssertions;
using TaskManagement.Infrastructure.Persistence.Converters;

namespace TaskManagement.UnitTests.Infrastructure.Persistence;

public class UtcDateTimeConverterTests
{
    private static readonly DateTime StoredValue = new(2026, 12, 21, 10, 30, 15, DateTimeKind.Unspecified);

    private readonly UtcDateTimeConverter _sut = new();

    [Fact]
    public void ConvertFromProvider_UnspecifiedValue_IsMarkedUtcWithSameClockTime()
    {
        var result = (DateTime)_sut.ConvertFromProvider(StoredValue)!;

        result.Kind.Should().Be(DateTimeKind.Utc);
        result.Ticks.Should().Be(StoredValue.Ticks);

        // On a machine set to UTC, ToUniversalTime() returns the same value as SpecifyKind, so the checks above
        // cannot tell them apart there. Checking the expression EF Core runs does, whatever the machine's time zone.
        var expression = _sut.ConvertFromProviderExpression;
        var call = expression.Body.Should().BeAssignableTo<MethodCallExpression>().Subject;
        call.Method.Should().BeSameAs(typeof(DateTime).GetMethod(nameof(DateTime.SpecifyKind)));
        call.Arguments[0].Should().BeSameAs(expression.Parameters[0]);
        call.Arguments[1].Should().BeAssignableTo<ConstantExpression>()
            .Which.Value.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void ConvertToProvider_UnspecifiedValue_IsWrittenWithSameTicksAndKind()
    {
        var result = (DateTime)_sut.ConvertToProvider(StoredValue)!;

        result.Ticks.Should().Be(StoredValue.Ticks);
        result.Kind.Should().Be(DateTimeKind.Unspecified);
    }
}
