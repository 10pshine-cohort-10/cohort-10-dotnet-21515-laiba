using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Api.Constants;
using TaskManagement.Api.Extensions;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Api.Controllers;

/// <summary>
/// The current user, the user list and role management.
/// </summary>
[ApiController]
[Route(ApiRoutes.Users)]
[Authorize]
[Produces("application/json")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    public UsersController(IUserService userService)
    {
        ArgumentNullException.ThrowIfNull(userService);

        _userService = userService;
    }

    /// <summary>
    /// Gets the currently authenticated user. The user id is taken from the access token only.
    /// </summary>
    [HttpGet(ApiRoutes.CurrentUser)]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetCurrentUser(CancellationToken cancellationToken)
    {
        var user = await _userService.GetCurrentUserAsync(User.GetUserId(), cancellationToken);
        return Ok(user);
    }

    /// <summary>
    /// Gets a page of users (id, name, email, role and avatar only), optionally only those with one role or
    /// whose name or email contains the search text. Admin only.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType(typeof(PagedResult<UserSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<UserSummaryDto>>> GetUsers(
        [FromQuery] UserQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var users = await _userService.GetUsersAsync(query, cancellationToken);
        return Ok(users);
    }

    /// <summary>
    /// Gives a user the Admin or User role. Admin only. Refused with 409 when it would leave no Admin, or when
    /// another change to the same role collides with it. The user's existing sessions end, so the new role
    /// applies from their next sign-in.
    /// </summary>
    [HttpPut(ApiRoutes.UserRole)]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserSummaryDto>> ChangeRole(
        Guid id,
        ChangeRoleRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await _userService.ChangeRoleAsync(User.GetUserId(), id, request, cancellationToken);
        return Ok(user);
    }
}
