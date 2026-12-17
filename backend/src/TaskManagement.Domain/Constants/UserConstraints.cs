namespace TaskManagement.Domain.Constants;

/// <summary>
/// Field limits for user accounts, shared by request validation and the database mapping.
/// </summary>
public static class UserConstraints
{
    public const int NameMaxLength = 100;
    public const int EmailMaxLength = 256;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;
}
