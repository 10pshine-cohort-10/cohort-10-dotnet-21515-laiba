namespace TaskManagement.Api.Constants;

/// <summary>
/// Names of the authorization policies registered at startup.
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Requires the authenticated user to be in the Admin role.</summary>
    public const string AdminOnly = "AdminOnly";
}
