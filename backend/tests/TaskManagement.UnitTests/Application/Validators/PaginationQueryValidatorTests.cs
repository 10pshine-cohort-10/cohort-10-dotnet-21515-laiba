using FluentAssertions;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.Validators;

namespace TaskManagement.UnitTests.Application.Validators;

public class PaginationQueryValidatorTests
{
    private readonly PaginationQueryValidator _sut = new();

    [Fact]
    public void Validate_Defaults_IsValid()
    {
        var result = _sut.Validate(new PaginationQuery());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_MaximumPageAndPageSize_IsValidAndRowOffsetFitsInInt()
    {
        var query = new PaginationQuery { Page = PaginationQuery.MaxPage, PageSize = PaginationQuery.MaxPageSize };

        var result = _sut.Validate(query);

        result.IsValid.Should().BeTrue();
        ((query.Page - 1L) * query.PageSize).Should().BeLessThanOrEqualTo(int.MaxValue);
    }

    [Theory]
    [InlineData(0, 20, nameof(PaginationQuery.Page))]
    [InlineData(PaginationQuery.MaxPage + 1, 20, nameof(PaginationQuery.Page))]
    [InlineData(int.MaxValue, 20, nameof(PaginationQuery.Page))]
    [InlineData(1073741825, 4, nameof(PaginationQuery.Page))]
    [InlineData(1, 0, nameof(PaginationQuery.PageSize))]
    [InlineData(1, PaginationQuery.MaxPageSize + 1, nameof(PaginationQuery.PageSize))]
    public void Validate_OutOfRange_ReturnsErrorForThatField(int page, int pageSize, string expectedProperty)
    {
        ArgumentNullException.ThrowIfNull(expectedProperty);

        var result = _sut.Validate(new PaginationQuery { Page = page, PageSize = pageSize });

        result.Errors.Should().ContainSingle(e => e.PropertyName == expectedProperty);
    }
}
