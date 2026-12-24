using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Tasks;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Models;
using TaskManagement.Domain.Constants;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Services;

public sealed class TaskService : ITaskService
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IIdentityService _identityService;
    private readonly IValidator<SaveTaskRequest> _saveValidator;
    private readonly IValidator<UpdateTaskStatusRequest> _statusValidator;
    private readonly IValidator<TaskQuery> _queryValidator;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TaskService> _logger;

    public TaskService(
        ITaskRepository taskRepository,
        ICategoryRepository categoryRepository,
        IIdentityService identityService,
        IValidator<SaveTaskRequest> saveValidator,
        IValidator<UpdateTaskStatusRequest> statusValidator,
        IValidator<TaskQuery> queryValidator,
        TimeProvider timeProvider,
        ILogger<TaskService> logger)
    {
        ArgumentNullException.ThrowIfNull(taskRepository);
        ArgumentNullException.ThrowIfNull(categoryRepository);
        ArgumentNullException.ThrowIfNull(identityService);
        ArgumentNullException.ThrowIfNull(saveValidator);
        ArgumentNullException.ThrowIfNull(statusValidator);
        ArgumentNullException.ThrowIfNull(queryValidator);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _taskRepository = taskRepository;
        _categoryRepository = categoryRepository;
        _identityService = identityService;
        _saveValidator = saveValidator;
        _statusValidator = statusValidator;
        _queryValidator = queryValidator;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<TaskDto> CreateAsync(
        SaveTaskRequest request,
        RequestingUser requester,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(requester);

        EnsureAdmin(requester);
        await _saveValidator.ValidateAndThrowAsync(request, cancellationToken);
        EnsureDueDateNotInPast(request.DueDate);
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        await EnsureAssignableAsync(request.AssignedToUserId, cancellationToken);

        var task = new TaskItem(
            request.Title.Trim(),
            request.Description?.Trim(),
            request.Priority,
            request.DueDate,
            request.CategoryId,
            request.AssignedToUserId,
            requester.UserId,
            UtcNow());

        _taskRepository.Add(task);
        await _taskRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Task {TaskId} created by {UserId} and assigned to {AssigneeId}",
            task.Id,
            requester.UserId,
            task.AssignedToUserId);

        return await GetExistingAsync(task.Id, cancellationToken);
    }

    public async Task<TaskDto> UpdateAsync(
        Guid taskId,
        SaveTaskRequest request,
        RequestingUser requester,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(requester);

        EnsureAdmin(requester);
        await _saveValidator.ValidateAndThrowAsync(request, cancellationToken);

        var task = await _taskRepository.GetForUpdateAsync(taskId, requester.TaskScope, cancellationToken)
            ?? throw TaskNotFound(taskId);

        // An overdue task stays editable as long as its due date is left unchanged.
        if (request.DueDate != task.DueDate)
        {
            EnsureDueDateNotInPast(request.DueDate);
        }

        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);

        var assigneeChanged = request.AssignedToUserId != task.AssignedToUserId;
        if (assigneeChanged)
        {
            await EnsureAssignableAsync(request.AssignedToUserId, cancellationToken);
        }

        var now = UtcNow();
        task.UpdateDetails(
            request.Title.Trim(),
            request.Description?.Trim(),
            request.Priority,
            request.DueDate,
            request.CategoryId,
            now);

        if (assigneeChanged)
        {
            task.AssignTo(request.AssignedToUserId, now);
        }

        // Throws ConflictException (409) if another request changed the assignee after it was read, so the requested
        // assignee, or an explicit unassignment, is never reported as saved while a different one is kept.
        await _taskRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Task {TaskId} updated by {UserId}", task.Id, requester.UserId);
        if (assigneeChanged)
        {
            _logger.LogInformation(
                "Task {TaskId} reassigned to {AssigneeId} by {UserId}",
                task.Id,
                task.AssignedToUserId,
                requester.UserId);
        }

        return await GetExistingAsync(task.Id, cancellationToken);
    }

    public async Task<TaskDto> UpdateStatusAsync(
        Guid taskId,
        UpdateTaskStatusRequest request,
        RequestingUser requester,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(requester);

        await _statusValidator.ValidateAndThrowAsync(request, cancellationToken);

        // A User can only load tasks assigned to them; anything else is reported as not found.
        var task = await _taskRepository.GetForUpdateAsync(taskId, requester.TaskScope, cancellationToken)
            ?? throw NotFoundFor(taskId, requester);

        var previousStatus = task.Status;
        task.ChangeStatus(request.Status, UtcNow());

        try
        {
            // Saved only if the task still has the assignee read above, so a User whose task was reassigned or
            // unassigned in the meantime cannot change it.
            await _taskRepository.SaveChangesAsync(cancellationToken);
        }
        catch (ConflictException) when (!requester.IsAdmin)
        {
            throw NotFoundFor(taskId, requester);
        }

        _logger.LogInformation(
            "Task {TaskId} status changed from {PreviousStatus} to {Status} by {UserId}",
            task.Id,
            previousStatus,
            task.Status,
            requester.UserId);

        // Read back within the requester's scope, so a task reassigned right after the save is not shown to them.
        return await _taskRepository.GetByIdAsync(task.Id, requester.TaskScope, cancellationToken)
            ?? throw NotFoundFor(taskId, requester);
    }

    public async Task DeleteAsync(Guid taskId, RequestingUser requester, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requester);

        EnsureAdmin(requester);

        var task = await _taskRepository.GetForUpdateAsync(taskId, requester.TaskScope, cancellationToken)
            ?? throw TaskNotFound(taskId);

        _taskRepository.Remove(task);
        await _taskRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Task {TaskId} deleted by {UserId}", taskId, requester.UserId);
    }

    public async Task<TaskDto> GetByIdAsync(
        Guid taskId,
        RequestingUser requester,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requester);

        return await _taskRepository.GetByIdAsync(taskId, requester.TaskScope, cancellationToken)
            ?? throw NotFoundFor(taskId, requester);
    }

    public async Task<PagedResult<TaskDto>> GetTasksAsync(
        TaskQuery query,
        RequestingUser requester,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(requester);

        await _queryValidator.ValidateAndThrowAsync(query, cancellationToken);

        return await _taskRepository.GetPagedAsync(query, requester.TaskScope, cancellationToken);
    }

    private static void EnsureAdmin(RequestingUser requester)
    {
        // Defence in depth: the controller's AdminOnly policy already blocks non-admins.
        if (!requester.IsAdmin)
        {
            throw new ForbiddenException(ErrorMessages.AdminOnly);
        }
    }

    private void EnsureDueDateNotInPast(DateOnly? dueDate)
    {
        if (dueDate < DateOnly.FromDateTime(UtcNow()))
        {
            throw ValidationError(nameof(SaveTaskRequest.DueDate), ErrorMessages.DueDateInPast);
        }
    }

    private async Task EnsureCategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        if (!await _categoryRepository.ExistsAsync(categoryId, cancellationToken))
        {
            throw ValidationError(nameof(SaveTaskRequest.CategoryId), ErrorMessages.CategoryNotFound);
        }
    }

    private async Task EnsureAssignableAsync(Guid? userId, CancellationToken cancellationToken)
    {
        if (userId is null)
        {
            return;
        }

        var roles = await _identityService.GetUserRolesAsync(userId.Value, cancellationToken);
        if (roles is null || !roles.Contains(Roles.User) || roles.Contains(Roles.Admin))
        {
            throw ValidationError(nameof(SaveTaskRequest.AssignedToUserId), ErrorMessages.AssigneeNotAssignable);
        }
    }

    private async Task<TaskDto> GetExistingAsync(Guid taskId, CancellationToken cancellationToken) =>
        await _taskRepository.GetByIdAsync(taskId, assignedToUserId: null, cancellationToken)
            ?? throw TaskNotFound(taskId);

    private NotFoundException NotFoundFor(Guid taskId, RequestingUser requester)
    {
        if (!requester.IsAdmin)
        {
            _logger.LogWarning(
                "Task {TaskId} not found or not assigned to requesting user {UserId}",
                taskId,
                requester.UserId);
        }

        return TaskNotFound(taskId);
    }

    private static NotFoundException TaskNotFound(Guid taskId) => new($"Task '{taskId}' was not found.");

    private static ValidationException ValidationError(string propertyName, string message) =>
        new([new ValidationFailure(propertyName, message)]);

    private DateTime UtcNow() => _timeProvider.GetUtcNow().UtcDateTime;
}
