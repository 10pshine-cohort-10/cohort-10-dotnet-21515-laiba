using FluentAssertions;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Constants;

namespace TaskManagement.UnitTests.Application.Validators;

public class UserQueryValidatorTests
{
    private readonly UserQueryValidator _sut = new();

    [Theory]
    [InlineData(null)]
    [InlineData(Roles.Admin)]
    [InlineData(Roles.User)]
    public void Validate_NoRoleOrKnownRole_IsValid(string? role)
    {
        _sut.Validate(new UserQuery { Role = role }).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("Owner")]
    [InlineData("user")]
    [InlineData("")]
    public void Validate_UnknownRole_ReturnsRoleError(string role)
    {
        ArgumentNullException.ThrowIfNull(role);

        _sut.Validate(new UserQuery { Role = role }).Errors
            .Should().ContainSingle(e => e.PropertyName == nameof(UserQuery.Role));
    }

    [Fact]
    public void Validate_PageSizeAboveMaximum_ReturnsPageSizeError()
    {
        var query = new UserQuery { PageSize = PaginationQuery.MaxPageSize + 1 };

        _sut.Validate(query).Errors.Should().ContainSingle(e => e.PropertyName == nameof(UserQuery.PageSize));
    }
}
