using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Tasks;
using TaskManagement.Application.Models;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Task use cases. Admins can create, edit, reassign and delete any task; Users can only
/// view their assigned tasks and change their status.
/// </summary>
public interface ITaskService
{
    Task<TaskDto> CreateAsync(SaveTaskRequest request, RequestingUser requester, CancellationToken cancellationToken);

    Task<TaskDto> UpdateAsync(
        Guid taskId,
        SaveTaskRequest request,
        RequestingUser requester,
        CancellationToken cancellationToken);

    Task<TaskDto> UpdateStatusAsync(
        Guid taskId,
        UpdateTaskStatusRequest request,
        RequestingUser requester,
        CancellationToken cancellationToken);

    Task DeleteAsync(Guid taskId, RequestingUser requester, CancellationToken cancellationToken);

    Task<TaskDto> GetByIdAsync(Guid taskId, RequestingUser requester, CancellationToken cancellationToken);

    Task<PagedResult<TaskDto>> GetTasksAsync(
        TaskQuery query,
        RequestingUser requester,
        CancellationToken cancellationToken);
}
