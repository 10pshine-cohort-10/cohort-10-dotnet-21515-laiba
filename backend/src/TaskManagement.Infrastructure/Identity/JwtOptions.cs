using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace TaskManagement.Infrastructure.Identity;

/// <summary>
/// JWT settings. Issuer, audience and lifetime live in appsettings.json;
/// the signing key must come from user-secrets (or another secret store).
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    // HS256 needs a key of at least 256 bits.
    public const int MinSigningKeyLength = 32;

    public const int DefaultAccessTokenLifetimeMinutes = 60;

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Required]
    [MinLength(MinSigningKeyLength)]
    public string SigningKey { get; init; } = string.Empty;

    [Range(1, 1440)]
    public int AccessTokenLifetimeMinutes { get; init; } = DefaultAccessTokenLifetimeMinutes;

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}
