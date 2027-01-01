using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.DTOs.Tasks;

/// <summary>
/// New status for a task.
/// </summary>
public sealed record UpdateTaskStatusRequest(TaskItemStatus Status);
