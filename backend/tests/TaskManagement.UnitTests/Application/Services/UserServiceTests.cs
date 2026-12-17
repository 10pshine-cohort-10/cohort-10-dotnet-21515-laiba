using FluentAssertions;
using FluentValidation;
using Moq;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Services;
using TaskManagement.Application.Validators;

namespace TaskManagement.UnitTests.Application.Services;

public class UserServiceTests
{
    private readonly Mock<IIdentityService> _identityService = new();
    private readonly UserService _sut;

    public UserServiceTests()
    {
        _sut = new UserService(_identityService.Object, new PaginationQueryValidator());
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
        var query = new PaginationQuery { PageSize = PaginationQuery.MaxPageSize + 1 };

        var act = () => _sut.GetUsersAsync(query, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _identityService.VerifyNoOtherCalls();
    }
}
