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
    public const int BioMaxLength = 500;
    public const int PhoneNumberMaxLength = 32;

    // Server-generated avatar file names: 32 hex digits plus an extension such as ".webp".
    public const int AvatarFileNameMaxLength = 64;

    public const int SearchMaxLength = 100;
}
