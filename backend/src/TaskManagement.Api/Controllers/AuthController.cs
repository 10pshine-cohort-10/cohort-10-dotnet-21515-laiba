using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TaskManagement.Api.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Api.Controllers;

/// <summary>
/// Public registration, login and account recovery endpoints.
/// </summary>
[ApiController]
[Route(ApiRoutes.Auth)]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IAccountService _accountService;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    public AuthController(IAuthService authService, IAccountService accountService)
    {
        ArgumentNullException.ThrowIfNull(authService);
        ArgumentNullException.ThrowIfNull(accountService);

        _authService = authService;
        _accountService = accountService;
    }

    /// <summary>
    /// Registers a new account. The account is always created with the User role.
    /// Limited per client IP address.
    /// </summary>
    [HttpPost(ApiRoutes.Register)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Register)]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<UserDto>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await _authService.RegisterAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, user);
    }

    /// <summary>
    /// Authenticates with email and password and returns a JWT access token. Limited per client IP address.
    /// </summary>
    [HttpPost(ApiRoutes.Login)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var response = await _authService.LoginAsync(request, cancellationToken);
        return Ok(response);
    }

    /// <summary>
    /// Emails a password reset link if an account uses this email. The response is the same whether or not it
    /// does, so it never reveals which emails are registered. Limited per client IP address.
    /// </summary>
    [HttpPost(ApiRoutes.ForgotPassword)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.AccountSecurity)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _accountService.RequestPasswordResetAsync(request, cancellationToken);
        return Accepted();
    }

    /// <summary>
    /// Sets a new password with the user id and token from a reset link. The link works once, expires, and the
    /// reset signs the account out everywhere. Limited per client IP address.
    /// </summary>
    [HttpPost(ApiRoutes.ResetPassword)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.AccountSecurity)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _accountService.ResetPasswordAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Changes the sign-in email with the values from an email change link. Anonymous, so the link also works
    /// in a browser where the user is not signed in. Limited per client IP address.
    /// </summary>
    [HttpPost(ApiRoutes.ConfirmEmailChange)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.AccountSecurity)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ConfirmEmailChange(
        ConfirmEmailChangeRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _accountService.ConfirmEmailChangeAsync(request, cancellationToken);
        return NoContent();
    }
}
