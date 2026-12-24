using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.DTOs.Tasks;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Constants;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.Infrastructure.Persistence.Configurations;
using TaskManagement.Infrastructure.Persistence.Repositories;
using TaskManagement.UnitTests.Common;

namespace TaskManagement.UnitTests.Infrastructure.Persistence;

public class TaskRepositoryTests : IAsyncLifetime
{
    private const string Password = "Str0ng!Pass";
    private static readonly DateTime BaseTime = new(2026, 6, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime UpdatedTime = BaseTime.AddHours(3);
    private static readonly Guid Work = CategoryConfiguration.SeededCategories["Work"];
    private static readonly Guid Study = CategoryConfiguration.SeededCategories["Study"];

    private readonly IdentityTestHost _host = new();
    private ITaskRepository _sut = null!;
    private Guid _adminId;
    private Guid _aliceId;
    private Guid _bobId;

    public async Task InitializeAsync()
    {
        await _host.SeedRolesAsync();
        var identity = _host.Get<IIdentityService>();
        _adminId = (await identity.CreateUserAsync("Admin", "admin@example.com", Password, Roles.Admin, CancellationToken.None)).Id;
        _aliceId = (await identity.CreateUserAsync("Alice", "alice@example.com", Password, Roles.User, CancellationToken.None)).Id;
        _bobId = (await identity.CreateUserAsync("Bob", "bob@example.com", Password, Roles.User, CancellationToken.None)).Id;
        _sut = _host.Get<ITaskRepository>();
    }

    public async Task DisposeAsync() => await _host.DisposeAsync();

    [Fact]
    public async Task GetPagedAsync_UserScope_ReturnsOnlyTasksAssignedToThatUser()
    {
        await AddTasksAsync(
            NewTask("Alice 1", _aliceId),
            NewTask("Alice 2", _aliceId),
            NewTask("Bob 1", _bobId),
            NewTask("Unassigned", null));

        var result = await _sut.GetPagedAsync(new TaskQuery(), _aliceId, CancellationToken.None);

        result.TotalCount.Should().Be(2);
        result.Items.Should().OnlyContain(t => t.AssignedToUserId == _aliceId);
    }

    [Fact]
    public async Task GetPagedAsync_NoScope_ReturnsAllTasks()
    {
        await AddTasksAsync(NewTask("Alice 1", _aliceId), NewTask("Bob 1", _bobId), NewTask("Unassigned", null));

        var result = await _sut.GetPagedAsync(new TaskQuery(), assignedToUserId: null, CancellationToken.None);

        result.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task GetByIdAsync_TaskAssignedToAnotherUser_ReturnsNullForScopedUser()
    {
        var bobsTask = NewTask("Bob 1", _bobId);
        await AddTasksAsync(bobsTask);

        var asAlice = await _sut.GetByIdAsync(bobsTask.Id, _aliceId, CancellationToken.None);
        var asAdmin = await _sut.GetByIdAsync(bobsTask.Id, null, CancellationToken.None);

        asAlice.Should().BeNull();
        asAdmin.Should().NotBeNull();
    }

    [Fact]
    public async Task GetForUpdateAsync_TaskAssignedToAnotherUser_ReturnsNullForScopedUser()
    {
        var bobsTask = NewTask("Bob 1", _bobId);
        await AddTasksAsync(bobsTask);

        var result = await _sut.GetForUpdateAsync(bobsTask.Id, _aliceId, CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_AssignedTask_ResolvesCategoryAndAssigneeNames()
    {
        var task = NewTask("Alice 1", _aliceId, category: Study);
        await AddTasksAsync(task);

        var result = await _sut.GetByIdAsync(task.Id, null, CancellationToken.None);

        result!.CategoryName.Should().Be("Study");
        result.AssignedToName.Should().Be("Alice");
        result.CreatedByUserId.Should().Be(_adminId);
        result.Status.Should().Be(TaskItemStatus.Pending);
    }

    [Fact]
    public async Task GetByIdAsync_UnassignedTask_HasNoAssigneeName()
    {
        var task = NewTask("Unassigned", null);
        await AddTasksAsync(task);

        var result = await _sut.GetByIdAsync(task.Id, null, CancellationToken.None);

        result!.AssignedToUserId.Should().BeNull();
        result.AssignedToName.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_ReadBack_TimestampsAreUtcAndUnchanged()
    {
        var task = await AddTaskWithDistinctTimestampsAsync();

        var result = await _sut.GetByIdAsync(task.Id, null, CancellationToken.None);

        ShouldBeSameUtcInstant(result!.CreatedAtUtc, BaseTime);
        ShouldBeSameUtcInstant(result.UpdatedAtUtc, UpdatedTime);
    }

    [Fact]
    public async Task GetPagedAsync_ReadBack_TimestampsAreUtcAndUnchanged()
    {
        await AddTaskWithDistinctTimestampsAsync();

        var result = await _sut.GetPagedAsync(new TaskQuery(), null, CancellationToken.None);

        var item = result.Items.Should().ContainSingle().Subject;
        ShouldBeSameUtcInstant(item.CreatedAtUtc, BaseTime);
        ShouldBeSameUtcInstant(item.UpdatedAtUtc, UpdatedTime);
    }

    [Fact]
    public async Task GetForUpdateAsync_ReadBack_TimestampsAreUtcAndUnchanged()
    {
        var task = await AddTaskWithDistinctTimestampsAsync();

        var result = await _sut.GetForUpdateAsync(task.Id, null, CancellationToken.None);

        ShouldBeSameUtcInstant(result!.CreatedAtUtc, BaseTime);
        ShouldBeSameUtcInstant(result.UpdatedAtUtc, UpdatedTime);
    }

    [Fact]
    public async Task GetPagedAsync_Ordering_DueDateAscendingWithUndatedLastThenNewestFirst()
    {
        await AddTasksAsync(
            NewTask("No date, older", null, dueDate: null, createdAt: BaseTime),
            NewTask("No date, newer", null, dueDate: null, createdAt: BaseTime.AddHours(1)),
            NewTask("Due later", null, dueDate: new DateOnly(2026, 7, 20)),
            NewTask("Due sooner, older", null, dueDate: new DateOnly(2026, 7, 1), createdAt: BaseTime),
            NewTask("Due sooner, newer", null, dueDate: new DateOnly(2026, 7, 1), createdAt: BaseTime.AddHours(2)));

        var result = await _sut.GetPagedAsync(new TaskQuery(), null, CancellationToken.None);

        result.Items.Select(t => t.Title).Should().Equal(
            "Due sooner, newer",
            "Due sooner, older",
            "Due later",
            "No date, newer",
            "No date, older");
    }

    [Fact]
    public async Task GetPagedAsync_StatusPriorityAndCategoryFilters_ReturnOnlyMatchingTasks()
    {
        var match = NewTask("Match", null, category: Study, priority: TaskPriority.High);
        match.ChangeStatus(TaskItemStatus.InProgress, BaseTime);
        var wrongStatus = NewTask("Wrong status", null, category: Study, priority: TaskPriority.High);
        var wrongCategory = NewTask("Wrong category", null, category: Work, priority: TaskPriority.High);
        wrongCategory.ChangeStatus(TaskItemStatus.InProgress, BaseTime);
        var wrongPriority = NewTask("Wrong priority", null, category: Study, priority: TaskPriority.Low);
        wrongPriority.ChangeStatus(TaskItemStatus.InProgress, BaseTime);
        await AddTasksAsync(match, wrongStatus, wrongCategory, wrongPriority);

        var query = new TaskQuery { Status = TaskItemStatus.InProgress, Priority = TaskPriority.High, CategoryId = Study };
        var result = await _sut.GetPagedAsync(query, null, CancellationToken.None);

        result.Items.Should().ContainSingle().Which.Title.Should().Be("Match");
    }

    [Fact]
    public async Task GetPagedAsync_SecondPage_ReturnsRemainingItemsWithTotals()
    {
        await AddTasksAsync(Enumerable.Range(1, 5)
            .Select(i => NewTask($"Task {i}", null, dueDate: new DateOnly(2026, 7, i)))
            .ToArray());

        var result = await _sut.GetPagedAsync(new TaskQuery { Page = 2, PageSize = 2 }, null, CancellationToken.None);

        result.TotalCount.Should().Be(5);
        result.TotalPages.Should().Be(3);
        result.Items.Select(t => t.Title).Should().Equal("Task 3", "Task 4");
    }

    [Fact]
    public async Task GetPagedAsync_Search_MatchesPartOfTitleIgnoringCaseAndSurroundingSpaces()
    {
        await AddTasksAsync(
            NewTask("Quarterly REPORT", null),
            NewTask("Report review", null),
            NewTask("Team lunch", null));

        var result = await _sut.GetPagedAsync(new TaskQuery { Search = "  report " }, null, CancellationToken.None);

        result.Items.Select(t => t.Title).Should().BeEquivalentTo("Quarterly REPORT", "Report review");
        result.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task GetPagedAsync_BlankSearch_DoesNotFilter()
    {
        await AddTasksAsync(NewTask("Alpha", null), NewTask("Beta", null));

        var result = await _sut.GetPagedAsync(new TaskQuery { Search = "   " }, null, CancellationToken.None);

        result.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task GetPagedAsync_SearchWithStatusFilterAndPaging_PagesOnlyTasksMatchingBoth()
    {
        var tasks = Enumerable.Range(1, 3)
            .Select(i => NewTask($"Report {i}", null, dueDate: new DateOnly(2026, 7, i)))
            .Append(NewTask("Report pending", null, dueDate: new DateOnly(2026, 7, 4)))
            .Append(NewTask("Lunch", null, dueDate: new DateOnly(2026, 7, 5)))
            .ToArray();
        foreach (var task in tasks.Where(t => t.Title != "Report pending"))
        {
            task.ChangeStatus(TaskItemStatus.InProgress, BaseTime);
        }

        await AddTasksAsync(tasks);

        var query = new TaskQuery { Search = "report", Status = TaskItemStatus.InProgress, Page = 2, PageSize = 2 };
        var result = await _sut.GetPagedAsync(query, null, CancellationToken.None);

        result.TotalCount.Should().Be(3);
        result.TotalPages.Should().Be(2);
        result.Items.Should().ContainSingle().Which.Title.Should().Be("Report 3");
    }

    [Fact]
    public async Task GetPagedAsync_SearchWithUserScope_ReturnsOnlyOwnMatchingTasks()
    {
        await AddTasksAsync(NewTask("Alice report", _aliceId), NewTask("Bob report", _bobId));

        var result = await _sut.GetPagedAsync(new TaskQuery { Search = "report" }, _aliceId, CancellationToken.None);

        result.Items.Should().ContainSingle().Which.Title.Should().Be("Alice report");
    }

    [Fact]
    public async Task Remove_ExistingTask_DeletesIt()
    {
        var task = NewTask("Delete me", null);
        await AddTasksAsync(task);

        _sut.Remove((await _sut.GetForUpdateAsync(task.Id, null, CancellationToken.None))!);
        await _sut.SaveChangesAsync(CancellationToken.None);

        (await _sut.GetByIdAsync(task.Id, null, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_DeleteCategoryReferencedByTask_ThrowsDbUpdateException()
    {
        await AddTasksAsync(NewTask("Work task", null, category: Work));
        var context = _host.Get<AppDbContext>();
        context.Categories.Remove(await context.Categories.SingleAsync(c => c.Id == Work));

        var act = () => context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task SaveChangesAsync_DeleteUserAssignedToTask_ThrowsDbUpdateException()
    {
        await AddTasksAsync(NewTask("Alice 1", _aliceId));
        var context = _host.Get<AppDbContext>();
        context.Users.Remove(await context.Users.SingleAsync(u => u.Id == _aliceId));

        var act = () => context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task SaveChangesAsync_StatusChangeWithoutConcurrentChange_SavesIt()
    {
        var task = NewTask("Alice 1", _aliceId);
        await AddTasksAsync(task);

        var asAlice = (await _sut.GetForUpdateAsync(task.Id, _aliceId, CancellationToken.None))!;
        asAlice.ChangeStatus(TaskItemStatus.Completed, UpdatedTime);
        await _sut.SaveChangesAsync(CancellationToken.None);

        (await ReadAsync(task.Id)).Status.Should().Be(TaskItemStatus.Completed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChangesAsync_StatusChangeAfterTaskReassignedOrUnassigned_ThrowsConflictAndKeepsStatus(
        bool reassign)
    {
        var task = NewTask("Alice 1", _aliceId);
        await AddTasksAsync(task);
        var asAlice = (await _sut.GetForUpdateAsync(task.Id, _aliceId, CancellationToken.None))!;
        Guid? newAssignee = reassign ? _bobId : null;
        await InOtherRequestAsync(async repository =>
            (await repository.GetForUpdateAsync(task.Id, null, CancellationToken.None))!.AssignTo(newAssignee, UpdatedTime));

        asAlice.ChangeStatus(TaskItemStatus.Completed, UpdatedTime);
        var act = () => _sut.SaveChangesAsync(CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
        var saved = await ReadAsync(task.Id);
        saved.Status.Should().Be(TaskItemStatus.Pending);
        saved.AssignedToUserId.Should().Be(newAssignee);
    }

    [Fact]
    public async Task SaveChangesAsync_AdminKeepsTaskUnassignedWhileAnotherAdminAssignsIt_ThrowsConflictAndKeepsAssignment()
    {
        var task = NewTask("Unassigned", null);
        await AddTasksAsync(task);
        var asAdmin = (await _sut.GetForUpdateAsync(task.Id, null, CancellationToken.None))!;
        await InOtherRequestAsync(async repository =>
            (await repository.GetForUpdateAsync(task.Id, null, CancellationToken.None))!.AssignTo(_aliceId, UpdatedTime));

        asAdmin.UpdateDetails("Renamed", null, TaskPriority.High, null, Work, UpdatedTime);
        var act = () => _sut.SaveChangesAsync(CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
        var saved = await ReadAsync(task.Id);
        saved.AssignedToUserId.Should().Be(_aliceId);
        saved.Title.Should().Be("Unassigned");
    }

    [Fact]
    public async Task SaveChangesAsync_AdminUnassignsWhileAnotherAdminReassigns_ThrowsConflictAndKeepsReassignment()
    {
        var task = NewTask("Alice 1", _aliceId);
        await AddTasksAsync(task);
        var asAdmin = (await _sut.GetForUpdateAsync(task.Id, null, CancellationToken.None))!;
        await InOtherRequestAsync(async repository =>
            (await repository.GetForUpdateAsync(task.Id, null, CancellationToken.None))!.AssignTo(_bobId, UpdatedTime));

        asAdmin.AssignTo(null, UpdatedTime);
        var act = () => _sut.SaveChangesAsync(CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
        (await ReadAsync(task.Id)).AssignedToUserId.Should().Be(_bobId);
    }

    [Fact]
    public async Task SaveChangesAsync_AdminReassignsWithoutConcurrentChange_SavesIt()
    {
        var task = NewTask("Alice 1", _aliceId);
        await AddTasksAsync(task);

        var asAdmin = (await _sut.GetForUpdateAsync(task.Id, null, CancellationToken.None))!;
        asAdmin.AssignTo(_bobId, UpdatedTime);
        await _sut.SaveChangesAsync(CancellationToken.None);

        (await ReadAsync(task.Id)).AssignedToUserId.Should().Be(_bobId);
    }

    [Fact]
    public async Task SaveChangesAsync_StatusChangeOfTaskDeletedMeanwhile_ThrowsConflict()
    {
        var task = NewTask("Alice 1", _aliceId);
        await AddTasksAsync(task);
        var asAlice = (await _sut.GetForUpdateAsync(task.Id, _aliceId, CancellationToken.None))!;
        await InOtherRequestAsync(async repository =>
            repository.Remove((await repository.GetForUpdateAsync(task.Id, null, CancellationToken.None))!));

        asAlice.ChangeStatus(TaskItemStatus.Completed, UpdatedTime);
        var act = () => _sut.SaveChangesAsync(CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    // Another request: its own DbContext on the same database, saved before the test's own save.
    private async Task InOtherRequestAsync(Func<ITaskRepository, Task> change)
    {
        await using var context = new AppDbContext(_host.Get<DbContextOptions<AppDbContext>>());
        var repository = new TaskRepository(context);
        await change(repository);
        await repository.SaveChangesAsync(CancellationToken.None);
    }

    private async Task<TaskItem> ReadAsync(Guid taskId)
    {
        await using var context = new AppDbContext(_host.Get<DbContextOptions<AppDbContext>>());
        return await context.Tasks.AsNoTracking().SingleAsync(t => t.Id == taskId);
    }

    private TaskItem NewTask(
        string title,
        Guid? assignee,
        DateOnly? dueDate = null,
        Guid? category = null,
        TaskPriority priority = TaskPriority.Medium,
        DateTime? createdAt = null) =>
        new(title, null, priority, dueDate, category ?? Work, assignee, _adminId, createdAt ?? BaseTime);

    private async Task<TaskItem> AddTaskWithDistinctTimestampsAsync()
    {
        var task = NewTask("Timestamps", null, createdAt: BaseTime);
        task.ChangeStatus(TaskItemStatus.InProgress, UpdatedTime);
        await AddTasksAsync(task);
        return task;
    }

    // DateTime equality ignores Kind, so the kind is checked on its own.
    private static void ShouldBeSameUtcInstant(DateTime actual, DateTime expected)
    {
        actual.Kind.Should().Be(DateTimeKind.Utc);
        actual.Should().Be(expected);
    }

    private async Task AddTasksAsync(params TaskItem[] tasks)
    {
        var context = _host.Get<AppDbContext>();
        context.Tasks.AddRange(tasks);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
    }
}
