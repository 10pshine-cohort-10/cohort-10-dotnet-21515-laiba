using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.DTOs.Tasks;

/// <summary>
/// Task details sent when an Admin creates a task (POST) or replaces its details (PUT).
/// A null <see cref="AssignedToUserId"/> leaves the task unassigned.
/// </summary>
public sealed record SaveTaskRequest(
    string Title,
    string? Description,
    TaskPriority Priority,
    DateOnly? DueDate,
    Guid CategoryId,
    Guid? AssignedToUserId);
