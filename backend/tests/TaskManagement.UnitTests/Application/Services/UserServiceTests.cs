using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Services;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Constants;

namespace TaskManagement.UnitTests.Application.Services;

public class UserServiceTests
{
    private readonly Mock<IIdentityService> _identityService = new();
    private readonly UserService _sut;

    public UserServiceTests()
    {
        _sut = new UserService(
            _identityService.Object,
            new UserQueryValidator(),
            new ChangeRoleRequestValidator(),
            NullLogger<UserService>.Instance);
    }

    [Fact]
    public async Task GetCurrentUserAsync_UserDoesNotExist_ThrowsNotFoundException()
    {
        _identityService
            .Setup(s => s.GetUserByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserDto?)null);

        var act = () => _sut.GetCurrentUserAsync(Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetUsersAsync_PageSizeAboveMaximum_ThrowsValidationException()
    {
        var query = new UserQuery { PageSize = PaginationQuery.MaxPageSize + 1 };

        var act = () => _sut.GetUsersAsync(query, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _identityService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetUsersAsync_UnknownRole_ThrowsValidationException()
    {
        var query = new UserQuery { Role = "Owner" };

        var act = () => _sut.GetUsersAsync(query, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _identityService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetUsersAsync_RoleFilter_PassesPagingAndRoleToIdentityService()
    {
        var query = new UserQuery { Page = 2, PageSize = 10, Role = Roles.User };

        await _sut.GetUsersAsync(query, CancellationToken.None);

        _identityService.Verify(
            s => s.GetUsersAsync(2, 10, Roles.User, null, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("  jane  ", "jane")]
    [InlineData("   ", null)]
    public async Task GetUsersAsync_Search_PassesTrimmedSearchOrNullWhenBlank(string search, string? expected)
    {
        ArgumentNullException.ThrowIfNull(search);

        await _sut.GetUsersAsync(new UserQuery { Search = search }, CancellationToken.None);

        _identityService.Verify(
            s => s.GetUsersAsync(1, 20, null, expected, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetUsersAsync_SearchLongerThanMaximum_ThrowsValidationException()
    {
        var query = new UserQuery { Search = new string('a', UserConstraints.SearchMaxLength + 1) };

        var act = () => _sut.GetUsersAsync(query, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _identityService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ChangeRoleAsync_ValidRole_ReturnsUserFromIdentityService()
    {
        var userId = Guid.NewGuid();
        var promoted = new UserSummaryDto(userId, "Bob", "bob@example.com", Roles.Admin);
        _identityService
            .Setup(s => s.ChangeRoleAsync(userId, Roles.Admin, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RoleChange(promoted, Roles.User));

        var result = await _sut.ChangeRoleAsync(
            Guid.NewGuid(),
            userId,
            new ChangeRoleRequest(Roles.Admin),
            CancellationToken.None);

        result.Should().Be(promoted);
    }

    [Theory]
    [InlineData("Owner")]
    [InlineData("admin")]
    [InlineData("")]
    public async Task ChangeRoleAsync_UnknownRole_ThrowsValidationExceptionWithoutCallingIdentity(string role)
    {
        ArgumentNullException.ThrowIfNull(role);

        var act = () => _sut.ChangeRoleAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new ChangeRoleRequest(role),
            CancellationToken.None);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.ErrorMessage == ErrorMessages.InvalidRole);
        _identityService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ChangeRoleAsync_LastAdmin_RethrowsConflictException()
    {
        _identityService
            .Setup(s => s.ChangeRoleAsync(It.IsAny<Guid>(), Roles.User, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException(ErrorMessages.LastAdmin));

        var act = () => _sut.ChangeRoleAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new ChangeRoleRequest(Roles.User),
            CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>().WithMessage(ErrorMessages.LastAdmin);
    }
}
