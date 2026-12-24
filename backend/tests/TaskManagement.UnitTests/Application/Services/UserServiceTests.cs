using FluentAssertions;
using FluentValidation;
using Moq;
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
        _sut = new UserService(_identityService.Object, new UserQueryValidator());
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

        _identityService.Verify(s => s.GetUsersAsync(2, 10, Roles.User, It.IsAny<CancellationToken>()), Times.Once);
    }
}
