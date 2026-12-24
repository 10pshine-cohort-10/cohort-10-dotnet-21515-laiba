using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using TaskManagement.Api.Constants;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Api.Controllers;

/// <summary>
/// Serves stored profile pictures. Anonymous because an <c>img</c> element cannot send an access token; the
/// names are random 128-bit values that are only ever shown to signed-in users.
/// </summary>
[ApiController]
[Route(ApiRoutes.Avatars)]
[AllowAnonymous]
public sealed class AvatarsController : ControllerBase
{
    // A file name is never reused, so a picture can be cached for as long as the browser likes.
    private const string CacheControl = "public, max-age=31536000, immutable";

    private readonly IProfileService _profileService;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    public AvatarsController(IProfileService profileService)
    {
        ArgumentNullException.ThrowIfNull(profileService);

        _profileService = profileService;
    }

    /// <summary>
    /// Gets a profile picture by its server-generated file name.
    /// </summary>
    [HttpGet(ApiRoutes.AvatarByFileName)]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK, "image/png", "image/jpeg", "image/webp")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvatar(string fileName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var avatar = await _profileService.GetAvatarAsync(fileName, cancellationToken);
        if (avatar is null)
        {
            return NotFound();
        }

        Response.Headers[HeaderNames.CacheControl] = CacheControl;
        Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        Response.Headers[HeaderNames.ContentSecurityPolicy] = "default-src 'none'; sandbox";
        return File(avatar.Content, avatar.ContentType);
    }
}
