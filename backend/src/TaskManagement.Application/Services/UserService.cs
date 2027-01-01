using FluentValidation;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IIdentityService _identityService;
    private readonly IValidator<UserQuery> _queryValidator;

    public UserService(IIdentityService identityService, IValidator<UserQuery> queryValidator)
    {
        ArgumentNullException.ThrowIfNull(identityService);
        ArgumentNullException.ThrowIfNull(queryValidator);

        _identityService = identityService;
        _queryValidator = queryValidator;
    }

    public async Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _identityService.GetUserByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User '{userId}' was not found.");
    }

    public async Task<PagedResult<UserSummaryDto>> GetUsersAsync(
        UserQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        await _queryValidator.ValidateAndThrowAsync(query, cancellationToken);

        return await _identityService.GetUsersAsync(query.Page, query.PageSize, query.Role, cancellationToken);
    }
}
