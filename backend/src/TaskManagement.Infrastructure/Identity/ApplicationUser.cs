using Microsoft.AspNetCore.Identity;

namespace TaskManagement.Infrastructure.Identity;

/// <summary>
/// Identity user account. Lives in Infrastructure because ASP.NET Core Identity is a persistence concern.
/// The phone number uses Identity's own <see cref="IdentityUser{TKey}.PhoneNumber"/> column.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string Name { get; set; } = string.Empty;

    public string? Bio { get; set; }

    /// <summary>
    /// Server-generated name of the profile picture in file storage; the image itself is never in the database.
    /// </summary>
    public string? AvatarFileName { get; set; }

    /// <summary>
    /// When the account was created. Null for accounts created before this was recorded.
    /// </summary>
    public DateTime? CreatedAtUtc { get; set; }
}
