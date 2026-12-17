using FluentValidation;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IIdentityService _identityService;
    private readonly IValidator<PaginationQuery> _paginationValidator;

    public UserService(IIdentityService identityService, IValidator<PaginationQuery> paginationValidator)
    {
        ArgumentNullException.ThrowIfNull(identityService);
        ArgumentNullException.ThrowIfNull(paginationValidator);

        _identityService = identityService;
        _paginationValidator = paginationValidator;
    }

    public async Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _identityService.GetUserByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User '{userId}' was not found.");
    }

    public async Task<PagedResult<UserSummaryDto>> GetUsersAsync(
        PaginationQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        await _paginationValidator.ValidateAndThrowAsync(query, cancellationToken);

        return await _identityService.GetUsersAsync(query.Page, query.PageSize, cancellationToken);
    }
}
