namespace TaskManagement.Infrastructure.Identity;

/// <summary>
/// Credentials for the seeded Admin account. Must come from user-secrets; never commit them.
/// </summary>
public sealed class AdminSeedOptions
{
    public const string SectionName = "AdminSeed";
    public const string DefaultName = "Administrator";

    public string? Email { get; init; }

    public string? Password { get; init; }

    public string? Name { get; init; }
}
