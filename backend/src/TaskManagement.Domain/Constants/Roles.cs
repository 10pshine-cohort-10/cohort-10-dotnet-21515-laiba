namespace TaskManagement.Domain.Constants;

/// <summary>
/// Names of the application roles.
/// </summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";

    public static readonly IReadOnlyList<string> All = [Admin, User];
}
