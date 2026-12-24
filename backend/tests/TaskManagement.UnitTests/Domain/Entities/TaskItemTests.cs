using FluentAssertions;
using TaskManagement.Domain.Constants;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.UnitTests.Domain.Entities;

public class TaskItemTests
{
    private static readonly DateTime CreatedAt = new(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid CategoryId = Guid.NewGuid();
    private static readonly Guid CreatorId = Guid.NewGuid();

    [Fact]
    public void Constructor_ValidInput_StartsPendingWithTimestamps()
    {
        var assignee = Guid.NewGuid();

        var task = CreateTask(assignee);

        task.Id.Should().NotBeEmpty();
        task.Status.Should().Be(TaskItemStatus.Pending);
        task.AssignedToUserId.Should().Be(assignee);
        task.CreatedByUserId.Should().Be(CreatorId);
        task.CreatedAtUtc.Should().Be(CreatedAt);
        task.UpdatedAtUtc.Should().Be(CreatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankTitle_Throws(string title)
    {
        ArgumentNullException.ThrowIfNull(title);

        var act = () => new TaskItem(title, null, TaskPriority.Low, null, CategoryId, null, CreatorId, CreatedAt);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_TitleTooLong_Throws()
    {
        var title = new string('a', TaskConstraints.TitleMaxLength + 1);

        var act = () => new TaskItem(title, null, TaskPriority.Low, null, CategoryId, null, CreatorId, CreatedAt);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Constructor_UndefinedPriority_Throws()
    {
        var act = () => new TaskItem("Title", null, (TaskPriority)0, null, CategoryId, null, CreatorId, CreatedAt);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Constructor_EmptyCategory_Throws()
    {
        var act = () => new TaskItem("Title", null, TaskPriority.Low, null, Guid.Empty, null, CreatorId, CreatedAt);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AssignTo_EmptyGuid_Throws()
    {
        var task = CreateTask(assignee: null);

        var act = () => task.AssignTo(Guid.Empty, CreatedAt);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AssignTo_Null_UnassignsAndUpdatesTimestamp()
    {
        var task = CreateTask(Guid.NewGuid());
        var later = CreatedAt.AddHours(1);

        task.AssignTo(null, later);

        task.AssignedToUserId.Should().BeNull();
        task.UpdatedAtUtc.Should().Be(later);
    }

    [Fact]
    public void ChangeStatus_CompletedToPending_ReopensTask()
    {
        var task = CreateTask(assignee: null);
        task.ChangeStatus(TaskItemStatus.Completed, CreatedAt.AddHours(1));

        task.ChangeStatus(TaskItemStatus.Pending, CreatedAt.AddHours(2));

        task.Status.Should().Be(TaskItemStatus.Pending);
        task.UpdatedAtUtc.Should().Be(CreatedAt.AddHours(2));
    }

    [Fact]
    public void ChangeStatus_UndefinedStatus_Throws()
    {
        var task = CreateTask(assignee: null);

        var act = () => task.ChangeStatus((TaskItemStatus)99, CreatedAt);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void UpdateDetails_BlankDescription_StoresNull()
    {
        var task = CreateTask(assignee: null);

        task.UpdateDetails("New title", "   ", TaskPriority.High, null, CategoryId, CreatedAt.AddHours(1));

        task.Title.Should().Be("New title");
        task.Description.Should().BeNull();
        task.Priority.Should().Be(TaskPriority.High);
    }

    private static TaskItem CreateTask(Guid? assignee) =>
        new("Write report", "Quarterly numbers", TaskPriority.Medium, new DateOnly(2026, 2, 1), CategoryId, assignee, CreatorId, CreatedAt);
}
