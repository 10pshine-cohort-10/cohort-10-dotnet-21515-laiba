namespace TaskManagement.Domain.Enums;

/// <summary>
/// Progress of a task. Values start at 1 so a missing value (0) is never a valid status.
/// </summary>
public enum TaskItemStatus
{
    Pending = 1,
    InProgress = 2,
    Completed = 3,
}
