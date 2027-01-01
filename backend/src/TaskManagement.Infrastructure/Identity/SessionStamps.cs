using System.Security.Cryptography;
using System.Text;

namespace TaskManagement.Infrastructure.Identity;

/// <summary>
/// Derives the session stamp put in access tokens from Identity's security stamp. Only a hash goes into the
/// token, so the token never carries the stamp itself, which Identity also uses to protect its emailed tokens.
/// </summary>
internal static class SessionStamps
{
    private const int StampBytes = 16;

    public static string FromSecurityStamp(string? securityStamp)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(securityStamp ?? string.Empty));
        return Convert.ToBase64String(hash, 0, StampBytes);
    }

    public static bool Matches(string? securityStamp, string sessionStamp)
    {
        ArgumentNullException.ThrowIfNull(sessionStamp);

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(FromSecurityStamp(securityStamp)),
            Encoding.UTF8.GetBytes(sessionStamp));
    }
}
