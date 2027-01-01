namespace TaskManagement.Domain.Enums;

/// <summary>
/// Priority of a task. Values start at 1 so a missing value (0) is never a valid priority.
/// </summary>
public enum TaskPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
}
