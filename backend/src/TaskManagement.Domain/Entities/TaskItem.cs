using TaskManagement.Domain.Constants;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Domain.Entities;

/// <summary>
/// A task that an Admin creates and optionally assigns to a user.
/// State only changes through the methods below, which guard the entity's invariants.
/// </summary>
public sealed class TaskItem
{
    public TaskItem(
        string title,
        string? description,
        TaskPriority priority,
        DateOnly? dueDate,
        Guid categoryId,
        Guid? assignedToUserId,
        Guid createdByUserId,
        DateTime createdAtUtc)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Creator id is required.", nameof(createdByUserId));
        }

        Id = Guid.NewGuid();
        Status = TaskItemStatus.Pending;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;

        UpdateDetails(title, description, priority, dueDate, categoryId, createdAtUtc);
        AssignTo(assignedToUserId, createdAtUtc);
    }

    private TaskItem()
    {
    }

    public Guid Id { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public TaskItemStatus Status { get; private set; }

    public TaskPriority Priority { get; private set; }

    public DateOnly? DueDate { get; private set; }

    public Guid CategoryId { get; private set; }

    public Guid? AssignedToUserId { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public void UpdateDetails(
        string title,
        string? description,
        TaskPriority priority,
        DateOnly? dueDate,
        Guid categoryId,
        DateTime updatedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(title.Length, TaskConstraints.TitleMaxLength, nameof(title));
        if (description is not null)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(
                description.Length,
                TaskConstraints.DescriptionMaxLength,
                nameof(description));
        }

        EnsureDefined(priority, nameof(priority));
        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException("Category id is required.", nameof(categoryId));
        }

        Title = title;
        Description = string.IsNullOrWhiteSpace(description) ? null : description;
        Priority = priority;
        DueDate = dueDate;
        CategoryId = categoryId;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void AssignTo(Guid? userId, DateTime updatedAtUtc)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Assignee id must not be empty; use null to unassign.", nameof(userId));
        }

        AssignedToUserId = userId;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>
    /// Moves the task to any valid status, including reopening a completed task.
    /// </summary>
    public void ChangeStatus(TaskItemStatus status, DateTime updatedAtUtc)
    {
        EnsureDefined(status, nameof(status));

        Status = status;
        UpdatedAtUtc = updatedAtUtc;
    }

    private static void EnsureDefined<TEnum>(TEnum value, string paramName)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, $"Unknown {typeof(TEnum).Name} value.");
        }
    }
}
