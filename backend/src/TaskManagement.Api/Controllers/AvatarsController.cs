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
    // A file name is never reused, so its content never changes, but a replaced or removed picture must stop
    // being served at once. So no shared cache may keep a copy, and the browser must ask again before each
    // use. The ETag lets it do that cheaply: an unchanged picture is answered with 304 Not Modified, and a
    // retired one with 404.
    private const string CacheControl = "private, no-cache";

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
    /// Gets a profile picture by its server-generated file name. A request whose <c>If-None-Match</c> matches the
    /// picture's ETag gets 304 Not Modified.
    /// </summary>
    [HttpGet(ApiRoutes.AvatarByFileName)]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK, "image/png", "image/jpeg", "image/webp")]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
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
        var entityTag = new EntityTagHeaderValue($"\"{fileName}\"");
        return File(avatar.Content, avatar.ContentType, lastModified: null, entityTag);
    }
}
