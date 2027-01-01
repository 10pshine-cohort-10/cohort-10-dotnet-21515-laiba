using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.DTOs.Tasks;

/// <summary>
/// A task with its category and assignee names resolved.
/// </summary>
public sealed record TaskDto(
    Guid Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateOnly? DueDate,
    Guid CategoryId,
    string CategoryName,
    Guid? AssignedToUserId,
    string? AssignedToName,
    Guid CreatedByUserId,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
