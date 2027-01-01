using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Tasks;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Persistence for tasks. Every read takes an <c>assignedToUserId</c> scope: when it is not null,
/// only tasks assigned to that user are visible, and the restriction is applied in the database query.
/// </summary>
public interface ITaskRepository
{
    void Add(TaskItem task);

    void Remove(TaskItem task);

    /// <summary>
    /// Gets a tracked task for modification, or <c>null</c> if it does not exist within the scope.
    /// </summary>
    Task<TaskItem?> GetForUpdateAsync(Guid taskId, Guid? assignedToUserId, CancellationToken cancellationToken);

    Task<TaskDto?> GetByIdAsync(Guid taskId, Guid? assignedToUserId, CancellationToken cancellationToken);

    Task<PagedResult<TaskDto>> GetPagedAsync(
        TaskQuery query,
        Guid? assignedToUserId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Saves pending changes. Each update or delete applies only if the task still has the assignee it was read
    /// with; otherwise nothing is saved and a <see cref="Exceptions.ConflictException"/> is thrown.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
