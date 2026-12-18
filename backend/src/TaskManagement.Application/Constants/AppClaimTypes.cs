namespace TaskManagement.Application.Constants;

/// <summary>
/// Claim types written into, and read from, issued access tokens.
/// </summary>
public static class AppClaimTypes
{
    public const string UserId = "sub";
    public const string Email = "email";
    public const string Role = "role";
    public const string TokenId = "jti";
}
