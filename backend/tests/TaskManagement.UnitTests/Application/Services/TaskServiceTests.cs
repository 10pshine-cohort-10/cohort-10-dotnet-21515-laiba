using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Tasks;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Models;
using TaskManagement.Application.Services;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Constants;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.UnitTests.Common;

namespace TaskManagement.UnitTests.Application.Services;

public class TaskServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 6, 15);
    private static readonly Guid CategoryId = Guid.NewGuid();

    private readonly Mock<ITaskRepository> _taskRepository = new();
    private readonly Mock<ICategoryRepository> _categoryRepository = new();
    private readonly Mock<IIdentityService> _identityService = new();
    private readonly RequestingUser _admin = new(Guid.NewGuid(), isAdmin: true);
    private readonly RequestingUser _user = new(Guid.NewGuid(), isAdmin: false);
    private readonly TaskService _sut;

    public TaskServiceTests()
    {
        _categoryRepository
            .Setup(r => r.ExistsAsync(CategoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _taskRepository
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, Guid? _, CancellationToken _) => Dto(id));

        _sut = new TaskService(
            _taskRepository.Object,
            _categoryRepository.Object,
            _identityService.Object,
            new SaveTaskRequestValidator(),
            new UpdateTaskStatusRequestValidator(),
            new TaskQueryValidator(),
            new FixedTimeProvider(Now),
            NullLogger<TaskService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_AddsPendingTaskCreatedByAdmin()
    {
        var assignee = UserWithRoles(Roles.User);
        TaskItem? added = null;
        _taskRepository.Setup(r => r.Add(It.IsAny<TaskItem>())).Callback<TaskItem>(t => added = t);

        await _sut.CreateAsync(Request(dueDate: Today, assignee: assignee), _admin, CancellationToken.None);

        added.Should().NotBeNull();
        added!.Status.Should().Be(TaskItemStatus.Pending);
        added.CreatedByUserId.Should().Be(_admin.UserId);
        added.AssignedToUserId.Should().Be(assignee);
        added.DueDate.Should().Be(Today);
        _taskRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithoutAssignee_CreatesUnassignedTask()
    {
        TaskItem? added = null;
        _taskRepository.Setup(r => r.Add(It.IsAny<TaskItem>())).Callback<TaskItem>(t => added = t);

        await _sut.CreateAsync(Request(), _admin, CancellationToken.None);

        added!.AssignedToUserId.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_RequesterNotAdmin_ThrowsForbiddenException()
    {
        var act = () => _sut.CreateAsync(Request(), _user, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
        _taskRepository.Verify(r => r.Add(It.IsAny<TaskItem>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_DueDateInPast_ThrowsValidationException()
    {
        var act = () => _sut.CreateAsync(Request(dueDate: Today.AddDays(-1)), _admin, CancellationToken.None);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.PropertyName == nameof(SaveTaskRequest.DueDate));
    }

    [Fact]
    public async Task CreateAsync_UnknownCategory_ThrowsValidationException()
    {
        var request = Request() with { CategoryId = Guid.NewGuid() };

        var act = () => _sut.CreateAsync(request, _admin, CancellationToken.None);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.PropertyName == nameof(SaveTaskRequest.CategoryId));
    }

    [Fact]
    public async Task CreateAsync_AssigneeIsAdmin_ThrowsValidationException()
    {
        var adminAssignee = UserWithRoles(Roles.Admin);

        var act = () => _sut.CreateAsync(Request(assignee: adminAssignee), _admin, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _taskRepository.Verify(r => r.Add(It.IsAny<TaskItem>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_AssigneeDoesNotExist_ThrowsValidationException()
    {
        var unknown = Guid.NewGuid();
        _identityService
            .Setup(s => s.GetUserRolesAsync(unknown, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<string>?)null);

        var act = () => _sut.CreateAsync(Request(assignee: unknown), _admin, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task CreateAsync_AssigneeHasNoRole_ThrowsValidationException()
    {
        var roleless = UserWithRoles();

        var act = () => _sut.CreateAsync(Request(assignee: roleless), _admin, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task UpdateAsync_OverdueTaskWithUnchangedDueDate_UpdatesDetails()
    {
        var overdue = Today.AddDays(-10);
        var task = ExistingTask(dueDate: overdue);

        await _sut.UpdateAsync(task.Id, Request(dueDate: overdue) with { Title = "Renamed" }, _admin, CancellationToken.None);

        task.Title.Should().Be("Renamed");
        task.DueDate.Should().Be(overdue);
        _taskRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_DueDateChangedToPast_ThrowsValidationException()
    {
        var task = ExistingTask(dueDate: Today.AddDays(-10));

        var act = () => _sut.UpdateAsync(task.Id, Request(dueDate: Today.AddDays(-5)), _admin, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        task.DueDate.Should().Be(Today.AddDays(-10));
        _taskRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_DueDateRemovedFromOverdueTask_Succeeds()
    {
        var task = ExistingTask(dueDate: Today.AddDays(-3));

        await _sut.UpdateAsync(task.Id, Request(dueDate: null), _admin, CancellationToken.None);

        task.DueDate.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_ReassignToValidUser_ChangesAssignee()
    {
        var task = ExistingTask(assignee: Guid.NewGuid());
        var newAssignee = UserWithRoles(Roles.User);

        await _sut.UpdateAsync(task.Id, Request(assignee: newAssignee), _admin, CancellationToken.None);

        task.AssignedToUserId.Should().Be(newAssignee);
    }

    [Fact]
    public async Task UpdateAsync_ReassignToAdmin_ThrowsValidationExceptionAndKeepsAssignee()
    {
        var original = Guid.NewGuid();
        var task = ExistingTask(assignee: original);
        var adminAssignee = UserWithRoles(Roles.Admin);

        var act = () => _sut.UpdateAsync(task.Id, Request(assignee: adminAssignee), _admin, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        task.AssignedToUserId.Should().Be(original);
    }

    [Fact]
    public async Task UpdateAsync_NullAssignee_UnassignsTask()
    {
        var task = ExistingTask(assignee: Guid.NewGuid());

        await _sut.UpdateAsync(task.Id, Request(assignee: null), _admin, CancellationToken.None);

        task.AssignedToUserId.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_AssigneeUnchanged_DoesNotRecheckAssigneeRoles()
    {
        var assignee = Guid.NewGuid();
        var task = ExistingTask(assignee: assignee);

        await _sut.UpdateAsync(task.Id, Request(assignee: assignee) with { Title = "Edited" }, _admin, CancellationToken.None);

        task.Title.Should().Be("Edited");
        _identityService.Verify(
            s => s.GetUserRolesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_RequesterNotAdmin_ThrowsForbiddenException()
    {
        var task = ExistingTask(assignee: _user.UserId);

        var act = () => _sut.UpdateAsync(task.Id, Request(), _user, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task UpdateAsync_TaskDoesNotExist_ThrowsNotFoundException()
    {
        var act = () => _sut.UpdateAsync(Guid.NewGuid(), Request(), _admin, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateAsync_AssigneeChangedConcurrently_ThrowsConflictExceptionWithoutReturningTask()
    {
        var task = ExistingTask(assignee: UserWithRoles(Roles.User));
        _taskRepository
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException(ErrorMessages.TaskChangedConcurrently));

        var act = () => _sut.UpdateAsync(task.Id, Request(assignee: null), _admin, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
        _taskRepository.Verify(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateStatusAsync_AssigneeReopensCompletedTask_ChangesStatus()
    {
        var task = ExistingTask(assignee: _user.UserId, scope: _user.UserId);
        task.ChangeStatus(TaskItemStatus.Completed, Now.UtcDateTime);

        await _sut.UpdateStatusAsync(task.Id, new UpdateTaskStatusRequest(TaskItemStatus.Pending), _user, CancellationToken.None);

        task.Status.Should().Be(TaskItemStatus.Pending);
    }

    [Fact]
    public async Task UpdateStatusAsync_UserNotAssigned_ThrowsNotFoundException()
    {
        // The task exists, but only for an unscoped (admin) lookup; the user's scoped lookup finds nothing.
        var task = ExistingTask(assignee: Guid.NewGuid());

        var act = () => _sut.UpdateStatusAsync(
            task.Id,
            new UpdateTaskStatusRequest(TaskItemStatus.Completed),
            _user,
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        task.Status.Should().Be(TaskItemStatus.Pending);
    }

    [Fact]
    public async Task UpdateStatusAsync_Admin_CanChangeAnyTask()
    {
        var task = ExistingTask(assignee: Guid.NewGuid());

        await _sut.UpdateStatusAsync(task.Id, new UpdateTaskStatusRequest(TaskItemStatus.InProgress), _admin, CancellationToken.None);

        task.Status.Should().Be(TaskItemStatus.InProgress);
    }

    [Fact]
    public async Task UpdateStatusAsync_User_ReadsResponseWithinOwnScope()
    {
        var task = ExistingTask(assignee: _user.UserId, scope: _user.UserId);

        var result = await _sut.UpdateStatusAsync(
            task.Id,
            new UpdateTaskStatusRequest(TaskItemStatus.Completed),
            _user,
            CancellationToken.None);

        result.Id.Should().Be(task.Id);
        _taskRepository.Verify(r => r.GetByIdAsync(task.Id, _user.UserId, It.IsAny<CancellationToken>()), Times.Once);
        _taskRepository.Verify(r => r.GetByIdAsync(It.IsAny<Guid>(), null, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateStatusAsync_TaskReassignedAfterSave_ThrowsNotFoundExceptionWithoutReturningTask()
    {
        var task = ExistingTask(assignee: _user.UserId, scope: _user.UserId);
        _taskRepository
            .Setup(r => r.GetByIdAsync(task.Id, _user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskDto?)null);

        var act = () => _sut.UpdateStatusAsync(
            task.Id,
            new UpdateTaskStatusRequest(TaskItemStatus.Completed),
            _user,
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _taskRepository.Verify(r => r.GetByIdAsync(It.IsAny<Guid>(), null, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateStatusAsync_UserTaskReassignedBeforeSave_ThrowsNotFoundException()
    {
        var task = ExistingTask(assignee: _user.UserId, scope: _user.UserId);
        _taskRepository
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException(ErrorMessages.TaskChangedConcurrently));

        var act = () => _sut.UpdateStatusAsync(
            task.Id,
            new UpdateTaskStatusRequest(TaskItemStatus.Completed),
            _user,
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _taskRepository.Verify(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateStatusAsync_AdminTaskReassignedBeforeSave_ThrowsConflictException()
    {
        var task = ExistingTask(assignee: Guid.NewGuid());
        _taskRepository
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException(ErrorMessages.TaskChangedConcurrently));

        var act = () => _sut.UpdateStatusAsync(
            task.Id,
            new UpdateTaskStatusRequest(TaskItemStatus.Completed),
            _admin,
            CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task GetByIdAsync_User_IsScopedToOwnTasks()
    {
        var taskId = Guid.NewGuid();
        _taskRepository
            .Setup(r => r.GetByIdAsync(taskId, _user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskDto?)null);

        var act = () => _sut.GetByIdAsync(taskId, _user, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetTasksAsync_User_QueriesOnlyOwnTasks()
    {
        await _sut.GetTasksAsync(new TaskQuery(), _user, CancellationToken.None);

        _taskRepository.Verify(r => r.GetPagedAsync(It.IsAny<TaskQuery>(), _user.UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetTasksAsync_Admin_QueriesAllTasks()
    {
        await _sut.GetTasksAsync(new TaskQuery(), _admin, CancellationToken.None);

        _taskRepository.Verify(r => r.GetPagedAsync(It.IsAny<TaskQuery>(), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetTasksAsync_UserWithSearchAndFilter_PassesThemToRepositoryWithinOwnScope()
    {
        var query = new TaskQuery { Search = "report", Status = TaskItemStatus.InProgress };

        await _sut.GetTasksAsync(query, _user, CancellationToken.None);

        _taskRepository.Verify(r => r.GetPagedAsync(query, _user.UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetTasksAsync_SearchTooLong_ThrowsValidationExceptionWithoutQuerying()
    {
        var query = new TaskQuery { Search = new string('a', TaskConstraints.TitleMaxLength + 1) };

        var act = () => _sut.GetTasksAsync(query, _admin, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _taskRepository.Verify(
            r => r.GetPagedAsync(It.IsAny<TaskQuery>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_Admin_RemovesTask()
    {
        var task = ExistingTask(assignee: null);

        await _sut.DeleteAsync(task.Id, _admin, CancellationToken.None);

        _taskRepository.Verify(r => r.Remove(task), Times.Once);
        _taskRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_RequesterNotAdmin_ThrowsForbiddenException()
    {
        var task = ExistingTask(assignee: _user.UserId, scope: _user.UserId);

        var act = () => _sut.DeleteAsync(task.Id, _user, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
        _taskRepository.Verify(r => r.Remove(It.IsAny<TaskItem>()), Times.Never);
    }

    private static SaveTaskRequest Request(DateOnly? dueDate = null, Guid? assignee = null) =>
        new("Write report", "Quarterly numbers", TaskPriority.High, dueDate, CategoryId, assignee);

    private static TaskDto Dto(Guid id) =>
        new(id, "Write report", null, TaskItemStatus.Pending, TaskPriority.High, null, CategoryId, "Work", null, null, Guid.NewGuid(), Now.UtcDateTime, Now.UtcDateTime);

    private Guid UserWithRoles(params string[] roles)
    {
        var userId = Guid.NewGuid();
        _identityService
            .Setup(s => s.GetUserRolesAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roles);
        return userId;
    }

    /// <summary>
    /// A task the repository returns for an unscoped (admin) lookup and, if given, for <paramref name="scope"/>.
    /// </summary>
    private TaskItem ExistingTask(DateOnly? dueDate = null, Guid? assignee = null, Guid? scope = null)
    {
        var task = new TaskItem(
            "Write report",
            null,
            TaskPriority.Medium,
            dueDate,
            CategoryId,
            assignee,
            _admin.UserId,
            Now.UtcDateTime.AddDays(-30));

        _taskRepository
            .Setup(r => r.GetForUpdateAsync(task.Id, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);
        if (scope.HasValue)
        {
            _taskRepository
                .Setup(r => r.GetForUpdateAsync(task.Id, scope, It.IsAny<CancellationToken>()))
                .ReturnsAsync(task);
            _taskRepository
                .Setup(r => r.GetByIdAsync(task.Id, scope, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Dto(task.Id));
        }

        return task;
    }
}
