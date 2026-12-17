using Microsoft.AspNetCore.Identity;

namespace TaskManagement.Infrastructure.Identity;

/// <summary>
/// Identity user account. Lives in Infrastructure because ASP.NET Core Identity is a persistence concern.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string Name { get; set; } = string.Empty;
}
