using FluentValidation;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IIdentityService _identityService;
    private readonly IValidator<UserQuery> _queryValidator;
    private readonly IValidator<ChangeRoleRequest> _roleValidator;
    private readonly ILogger<UserService> _logger;

    public UserService(
        IIdentityService identityService,
        IValidator<UserQuery> queryValidator,
        IValidator<ChangeRoleRequest> roleValidator,
        ILogger<UserService> logger)
    {
        ArgumentNullException.ThrowIfNull(identityService);
        ArgumentNullException.ThrowIfNull(queryValidator);
        ArgumentNullException.ThrowIfNull(roleValidator);
        ArgumentNullException.ThrowIfNull(logger);

        _identityService = identityService;
        _queryValidator = queryValidator;
        _roleValidator = roleValidator;
        _logger = logger;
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

        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        return await _identityService.GetUsersAsync(
            query.Page,
            query.PageSize,
            query.Role,
            search,
            cancellationToken);
    }

    public async Task<UserSummaryDto> ChangeRoleAsync(
        Guid actorUserId,
        Guid userId,
        ChangeRoleRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _roleValidator.ValidateAndThrowAsync(request, cancellationToken);

        try
        {
            var change = await _identityService.ChangeRoleAsync(userId, request.Role, cancellationToken);

            if (change.PreviousRole == change.User.Role)
            {
                _logger.LogInformation(
                    "Audit: user {ActorUserId} set the role of user {TargetUserId} to {Role}, which it already was",
                    actorUserId,
                    userId,
                    change.User.Role);
            }
            else
            {
                _logger.LogInformation(
                    "Audit: user {ActorUserId} changed the role of user {TargetUserId} from {PreviousRole} to {NewRole}",
                    actorUserId,
                    userId,
                    change.PreviousRole,
                    change.User.Role);
            }

            return change.User;
        }
        catch (Exception ex) when (ex is ConflictException or NotFoundException)
        {
            _logger.LogWarning(
                "Audit: user {ActorUserId} was refused changing the role of user {TargetUserId} to {Role}: {Reason}",
                actorUserId,
                userId,
                request.Role,
                ex.Message);
            throw;
        }
    }
}
