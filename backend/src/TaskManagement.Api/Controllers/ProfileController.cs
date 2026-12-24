using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TaskManagement.Api.Constants;
using TaskManagement.Api.Extensions;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Profile;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Api.Controllers;

/// <summary>
/// The signed-in user's own profile. Every endpoint acts on the user in the access token only, so nobody can
/// read or change another user's profile here, and none of them can change a role.
/// </summary>
[ApiController]
[Route(ApiRoutes.Profile)]
[Authorize]
[Produces("application/json")]
public sealed class ProfileController : ControllerBase
{
    /// <summary>The largest avatar upload request: the image limit plus room for the multipart headers.</summary>
    public const long MaxAvatarRequestBytes = AvatarRules.MaxBytes + (64 * 1024);

    private readonly IProfileService _profileService;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    public ProfileController(IProfileService profileService)
    {
        ArgumentNullException.ThrowIfNull(profileService);

        _profileService = profileService;
    }

    /// <summary>
    /// Gets the signed-in user's profile.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfileDto>> GetProfile(CancellationToken cancellationToken)
    {
        var profile = await _profileService.GetProfileAsync(User.GetUserId(), cancellationToken);
        return Ok(profile);
    }

    /// <summary>
    /// Updates the name, bio and phone number. Email, password and role have their own operations.
    /// </summary>
    [HttpPut]
    [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProfileDto>> UpdateProfile(
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var profile = await _profileService.UpdateProfileAsync(User.GetUserId(), request, cancellationToken);
        return Ok(profile);
    }

    /// <summary>
    /// Replaces the profile picture with a PNG, JPEG or WebP image of at most 2 MB and 64 to 4096 pixels per
    /// side, sent as the multipart form field <c>file</c>. The file's bytes are checked, not just its name.
    /// </summary>
    [HttpPut(ApiRoutes.ProfileAvatar)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxAvatarRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxAvatarRequestBytes)]
    [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileDto>> UploadAvatar(IFormFile file, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(file);

        await using var content = file.OpenReadStream();
        var profile = await _profileService.UploadAvatarAsync(
            User.GetUserId(),
            content,
            file.ContentType,
            cancellationToken);
        return Ok(profile);
    }

    /// <summary>
    /// Removes the profile picture.
    /// </summary>
    [HttpDelete(ApiRoutes.ProfileAvatar)]
    [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileDto>> RemoveAvatar(CancellationToken cancellationToken)
    {
        var profile = await _profileService.RemoveAvatarAsync(User.GetUserId(), cancellationToken);
        return Ok(profile);
    }

    /// <summary>
    /// Changes the password after checking the current one. Every other session ends; the response carries a
    /// new access token for this one. Limited per client IP address.
    /// </summary>
    [HttpPost(ApiRoutes.ProfilePassword)]
    [EnableRateLimiting(RateLimitPolicies.AccountSecurity)]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponse>> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var token = await _profileService.ChangePasswordAsync(User.GetUserId(), request, cancellationToken);
        return Ok(token);
    }

    /// <summary>
    /// Starts an email change by sending a confirmation link to the new address. The sign-in email changes only
    /// when that link is opened. Limited per client IP address. Returns 503 when the link cannot be sent: email
    /// is turned off or the queue is full.
    /// </summary>
    [HttpPost(ApiRoutes.ProfileEmail)]
    [EnableRateLimiting(RateLimitPolicies.AccountSecurity)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> RequestEmailChange(
        ChangeEmailRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _profileService.RequestEmailChangeAsync(User.GetUserId(), request, cancellationToken);
        return Accepted();
    }
}
