namespace TaskManagement.Domain.Constants;

/// <summary>
/// Field limits for tasks and categories, shared by request validation and the database mapping.
/// </summary>
public static class TaskConstraints
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;
    public const int CategoryNameMaxLength = 50;

    // Enums are stored as their names; the longest is "InProgress".
    public const int EnumMaxLength = 20;
}
