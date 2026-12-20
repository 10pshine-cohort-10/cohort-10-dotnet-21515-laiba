using System.Security.Claims;
using TaskManagement.Application.Constants;
using TaskManagement.Application.Models;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Api.Extensions;

/// <summary>
/// Reads values from the validated access token's claims.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Gets the authenticated user's id from the token's subject claim.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var value = principal.FindFirstValue(AppClaimTypes.UserId);

        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new InvalidOperationException("The authenticated principal has no valid user id claim.");
    }

    /// <summary>
    /// Describes the caller (id and whether they are an Admin) for the Application layer.
    /// </summary>
    public static RequestingUser ToRequestingUser(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        return new RequestingUser(principal.GetUserId(), principal.IsInRole(Roles.Admin));
    }
}
