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

    [Theory]
    [InlineData(0, 20, nameof(PaginationQuery.Page))]
    [InlineData(1, 0, nameof(PaginationQuery.PageSize))]
    [InlineData(1, PaginationQuery.MaxPageSize + 1, nameof(PaginationQuery.PageSize))]
    public void Validate_OutOfRange_ReturnsErrorForThatField(int page, int pageSize, string expectedProperty)
    {
        var result = _sut.Validate(new PaginationQuery { Page = page, PageSize = pageSize });

        result.Errors.Should().ContainSingle(e => e.PropertyName == expectedProperty);
    }
}
