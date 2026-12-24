using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Categories;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Tasks;
using TaskManagement.Domain.Constants;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.Infrastructure.Persistence.Configurations;

namespace TaskManagement.UnitTests.Api.Integration;

public class TasksEndpointsTests : IClassFixture<ApiFactory>
{
    private const string TasksUrl = "/api/tasks";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly Guid Work = CategoryConfiguration.SeededCategories["Work"];
    private static readonly Guid Study = CategoryConfiguration.SeededCategories["Study"];

    private readonly ApiFactory _factory;

    public TasksEndpointsTests(ApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

    public static TheoryData<string, string> ProtectedEndpoints => new()
    {
        { "GET", TasksUrl },
        { "POST", TasksUrl },
        { "GET", $"{TasksUrl}/{Guid.NewGuid()}" },
        { "PUT", $"{TasksUrl}/{Guid.NewGuid()}" },
        { "PATCH", $"{TasksUrl}/{Guid.NewGuid()}/status" },
        { "DELETE", $"{TasksUrl}/{Guid.NewGuid()}" },
        { "GET", "/api/categories" },
    };

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task Endpoint_NoToken_Returns401(string method, string url)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(url);

        var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };

        var response = await _factory.CreateClient().SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateTask_Admin_Returns201WithLocationAndPendingTask()
    {
        var assignee = await _factory.CreateUserAsync("create-assignee@example.com");
        var admin = await AdminClientAsync();
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7);

        var response = await admin.PostAsJsonAsync(TasksUrl, Request(assignee: assignee.Id, dueDate: dueDate), Json);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var task = await response.Content.ReadFromJsonAsync<TaskDto>(Json);
        response.Headers.Location!.AbsolutePath.Should().Be($"{TasksUrl}/{task!.Id}");
        task.Status.Should().Be(TaskItemStatus.Pending);
        task.AssignedToUserId.Should().Be(assignee.Id);
        task.AssignedToName.Should().Be(assignee.Name);
        task.CategoryName.Should().Be("Work");
        task.DueDate.Should().Be(dueDate);
    }

    [Fact]
    public async Task CreateTask_ResponseUsesEnumNames()
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync(TasksUrl, Request(), Json);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("status").GetString().Should().Be("Pending");
        body.GetProperty("priority").GetString().Should().Be("High");
    }

    [Fact]
    public async Task CreateTask_Response_TimestampsAreUtcWithZSuffix()
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync(TasksUrl, Request(), Json);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        ShouldBeUtcTimestamp(body, "createdAtUtc");
        ShouldBeUtcTimestamp(body, "updatedAtUtc");
    }

    [Fact]
    public async Task GetTasks_ListItems_TimestampsAreUtcWithZSuffix()
    {
        var marker = UniqueMarker();
        await CreateTaskAsync(Request() with { Title = $"Timestamps {marker}" });
        var admin = await AdminClientAsync();

        var body = await admin.GetFromJsonAsync<JsonElement>($"{TasksUrl}?search={marker}");

        var item = body.GetProperty("items").EnumerateArray().Should().ContainSingle().Subject;
        ShouldBeUtcTimestamp(item, "createdAtUtc");
        ShouldBeUtcTimestamp(item, "updatedAtUtc");
    }

    [Fact]
    public async Task UpdateStatus_Response_UpdatedAtUtcIsUtcWithZSuffix()
    {
        var admin = await AdminClientAsync();
        var task = await CreateTaskAsync(Request());

        var response = await admin.PatchAsJsonAsync(
            $"{TasksUrl}/{task.Id}/status",
            new UpdateTaskStatusRequest(TaskItemStatus.InProgress),
            Json);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        ShouldBeUtcTimestamp(body, "updatedAtUtc");
    }

    [Fact]
    public async Task CreateTask_UserToken_Returns403()
    {
        var user = _factory.CreateClientWithToken(await _factory.CreateUserAndLoginAsync("create-forbidden@example.com"));

        var response = await user.PostAsJsonAsync(TasksUrl, Request(), Json);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateTask_AssignToAdmin_Returns400()
    {
        var admin = await AdminClientAsync();
        var adminId = (await (await admin.GetAsync("/api/users/me")).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        var response = await admin.PostAsJsonAsync(TasksUrl, Request(assignee: adminId), Json);

        await ShouldBeValidationErrorAsync(response, nameof(SaveTaskRequest.AssignedToUserId), ErrorMessages.AssigneeNotAssignable);
    }

    [Fact]
    public async Task CreateTask_AssignToUnknownUser_Returns400()
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync(TasksUrl, Request(assignee: Guid.NewGuid()), Json);

        await ShouldBeValidationErrorAsync(response, nameof(SaveTaskRequest.AssignedToUserId), ErrorMessages.AssigneeNotAssignable);
    }

    [Fact]
    public async Task CreateTask_UnknownCategory_Returns400()
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync(TasksUrl, Request() with { CategoryId = Guid.NewGuid() }, Json);

        await ShouldBeValidationErrorAsync(response, nameof(SaveTaskRequest.CategoryId), ErrorMessages.CategoryNotFound);
    }

    [Fact]
    public async Task CreateTask_PastDueDate_Returns400()
    {
        var admin = await AdminClientAsync();
        var yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

        var response = await admin.PostAsJsonAsync(TasksUrl, Request(dueDate: yesterday), Json);

        await ShouldBeValidationErrorAsync(response, nameof(SaveTaskRequest.DueDate), ErrorMessages.DueDateInPast);
    }

    [Fact]
    public async Task CreateTask_MissingPriority_Returns400()
    {
        var admin = await AdminClientAsync();
        var body = $$"""{ "title": "No priority", "categoryId": "{{Work}}" }""";

        var response = await admin.PostAsync(TasksUrl, new StringContent(body, Encoding.UTF8, "application/json"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTask_UnknownPriorityName_Returns400()
    {
        var admin = await AdminClientAsync();
        var body = $$"""{ "title": "Bad priority", "priority": "Urgent", "categoryId": "{{Work}}" }""";

        var response = await admin.PostAsync(TasksUrl, new StringContent(body, Encoding.UTF8, "application/json"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetTasks_User_ReturnsOnlyTasksAssignedToThem()
    {
        var (owner, ownerClient) = await CreateUserClientAsync("list-owner@example.com");
        var other = await _factory.CreateUserAsync("list-other@example.com");
        var mine = await CreateTaskAsync(Request(assignee: owner));
        await CreateTaskAsync(Request(assignee: other.Id));
        await CreateTaskAsync(Request());

        var page = await (await ownerClient.GetAsync($"{TasksUrl}?pageSize=100"))
            .Content.ReadFromJsonAsync<PagedResult<TaskDto>>(Json);

        page!.Items.Should().ContainSingle().Which.Id.Should().Be(mine.Id);
        page.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task GetTasks_AdminWithFilters_ReturnsOnlyMatchingTasks()
    {
        var admin = await AdminClientAsync();
        var match = await CreateTaskAsync(Request() with { CategoryId = Study, Priority = TaskPriority.Low });
        await CreateTaskAsync(Request() with { CategoryId = Study, Priority = TaskPriority.High });

        var page = await (await admin.GetAsync($"{TasksUrl}?categoryId={Study}&priority=Low&status=Pending&pageSize=100"))
            .Content.ReadFromJsonAsync<PagedResult<TaskDto>>(Json);

        page!.Items.Should().Contain(t => t.Id == match.Id)
            .And.OnlyContain(t => t.CategoryId == Study && t.Priority == TaskPriority.Low && t.Status == TaskItemStatus.Pending);
    }

    [Fact]
    public async Task GetTasks_PageSizeAboveMaximum_Returns400()
    {
        var admin = await AdminClientAsync();

        var response = await admin.GetAsync($"{TasksUrl}?pageSize={PaginationQuery.MaxPageSize + 1}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetTasks_UserSearch_ReturnsOnlyOwnTasksWithMatchingTitle()
    {
        var marker = UniqueMarker();
        var (owner, ownerClient) = await CreateUserClientAsync("search-owner@example.com");
        var other = await _factory.CreateUserAsync("search-other@example.com");
        var match = await CreateTaskAsync(Request(assignee: owner) with { Title = $"Budget {marker}" });
        await CreateTaskAsync(Request(assignee: owner) with { Title = $"Lunch {marker}" });
        await CreateTaskAsync(Request(assignee: other.Id) with { Title = $"Budget {marker}" });

        var page = await ownerClient.GetFromJsonAsync<PagedResult<TaskDto>>(
            $"{TasksUrl}?search={Uri.EscapeDataString($"BUDGET {marker}")}",
            Json);

        page!.Items.Should().ContainSingle().Which.Id.Should().Be(match.Id);
        page.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task GetTasks_AdminSearchWithPriorityFilterAndPaging_PagesOnlyMatchingTasks()
    {
        var marker = UniqueMarker();
        var admin = await AdminClientAsync();
        for (var i = 1; i <= 3; i++)
        {
            await CreateTaskAsync(Request() with { Title = $"Audit {marker} {i}", Priority = TaskPriority.High });
        }

        await CreateTaskAsync(Request() with { Title = $"Audit {marker} low", Priority = TaskPriority.Low });

        var page = await admin.GetFromJsonAsync<PagedResult<TaskDto>>(
            $"{TasksUrl}?search={marker}&priority=High&page=2&pageSize=2",
            Json);

        page!.TotalCount.Should().Be(3);
        page.TotalPages.Should().Be(2);
        page.Items.Should().ContainSingle().Which.Priority.Should().Be(TaskPriority.High);
    }

    [Fact]
    public async Task GetTasks_SearchLongerThanTitleMaximum_Returns400()
    {
        var admin = await AdminClientAsync();

        var response = await admin.GetAsync($"{TasksUrl}?search={new string('a', TaskConstraints.TitleMaxLength + 1)}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetTask_AssignedUser_Returns200()
    {
        var (owner, ownerClient) = await CreateUserClientAsync("detail-owner@example.com");
        var task = await CreateTaskAsync(Request(assignee: owner));

        var response = await ownerClient.GetAsync($"{TasksUrl}/{task.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetTask_UserNotAssigned_Returns404()
    {
        var other = await _factory.CreateUserAsync("detail-other@example.com");
        var (_, intruder) = await CreateUserClientAsync("detail-intruder@example.com");
        var task = await CreateTaskAsync(Request(assignee: other.Id));

        var response = await intruder.GetAsync($"{TasksUrl}/{task.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task GetTask_Admin_CanViewAnyTask()
    {
        var other = await _factory.CreateUserAsync("detail-admin-view@example.com");
        var task = await CreateTaskAsync(Request(assignee: other.Id));

        var response = await (await AdminClientAsync()).GetAsync($"{TasksUrl}/{task.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UpdateTask_UserOnOwnTask_Returns403AndTaskUnchanged()
    {
        var (owner, ownerClient) = await CreateUserClientAsync("update-owner@example.com");
        var task = await CreateTaskAsync(Request(assignee: owner));

        var response = await ownerClient.PutAsJsonAsync($"{TasksUrl}/{task.Id}", Request(assignee: owner) with { Title = "Hijacked" }, Json);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await GetAsAdminAsync(task.Id)).Title.Should().Be(task.Title);
    }

    [Fact]
    public async Task UpdateTask_AdminReassigns_NewAssigneeSeesTaskAndPreviousDoesNot()
    {
        var (first, firstClient) = await CreateUserClientAsync("reassign-first@example.com");
        var (second, secondClient) = await CreateUserClientAsync("reassign-second@example.com");
        var task = await CreateTaskAsync(Request(assignee: first));

        var response = await (await AdminClientAsync())
            .PutAsJsonAsync($"{TasksUrl}/{task.Id}", Request(assignee: second), Json);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await firstClient.GetAsync($"{TasksUrl}/{task.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await secondClient.GetAsync($"{TasksUrl}/{task.Id}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UpdateTask_AdminAssignsPreviouslyUnassignedTask_Returns200()
    {
        var assignee = await _factory.CreateUserAsync("assign-later@example.com");
        var task = await CreateTaskAsync(Request());

        var response = await (await AdminClientAsync())
            .PutAsJsonAsync($"{TasksUrl}/{task.Id}", Request(assignee: assignee.Id), Json);

        (await response.Content.ReadFromJsonAsync<TaskDto>(Json))!.AssignedToUserId.Should().Be(assignee.Id);
    }

    [Fact]
    public async Task UpdateTask_OverdueTaskWithUnchangedDueDate_Returns200()
    {
        var overdue = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-5);
        var taskId = await InsertTaskDirectlyAsync(overdue);

        var response = await (await AdminClientAsync())
            .PutAsJsonAsync($"{TasksUrl}/{taskId}", Request(dueDate: overdue) with { Title = "Still editable" }, Json);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<TaskDto>(Json);
        updated!.Title.Should().Be("Still editable");
        updated.DueDate.Should().Be(overdue);
    }

    [Fact]
    public async Task UpdateTask_OverdueTaskMovedToAnotherPastDate_Returns400()
    {
        var overdue = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-5);
        var taskId = await InsertTaskDirectlyAsync(overdue);

        var response = await (await AdminClientAsync())
            .PutAsJsonAsync($"{TasksUrl}/{taskId}", Request(dueDate: overdue.AddDays(1)), Json);

        await ShouldBeValidationErrorAsync(response, nameof(SaveTaskRequest.DueDate), ErrorMessages.DueDateInPast);
    }

    [Fact]
    public async Task UpdateTask_UnknownTask_Returns404()
    {
        var response = await (await AdminClientAsync()).PutAsJsonAsync($"{TasksUrl}/{Guid.NewGuid()}", Request(), Json);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateStatus_AssigneeCompletesAndReopensTask_Returns200()
    {
        var (owner, ownerClient) = await CreateUserClientAsync("status-owner@example.com");
        var task = await CreateTaskAsync(Request(assignee: owner));
        var url = $"{TasksUrl}/{task.Id}/status";

        var completed = await ownerClient.PatchAsJsonAsync(url, new UpdateTaskStatusRequest(TaskItemStatus.Completed), Json);
        var reopened = await ownerClient.PatchAsJsonAsync(url, new UpdateTaskStatusRequest(TaskItemStatus.Pending), Json);

        completed.StatusCode.Should().Be(HttpStatusCode.OK);
        (await completed.Content.ReadFromJsonAsync<TaskDto>(Json))!.Status.Should().Be(TaskItemStatus.Completed);
        (await reopened.Content.ReadFromJsonAsync<TaskDto>(Json))!.Status.Should().Be(TaskItemStatus.Pending);
    }

    [Fact]
    public async Task UpdateStatus_UserNotAssigned_Returns404AndStatusUnchanged()
    {
        var other = await _factory.CreateUserAsync("status-other@example.com");
        var (_, intruder) = await CreateUserClientAsync("status-intruder@example.com");
        var task = await CreateTaskAsync(Request(assignee: other.Id));

        var response = await intruder.PatchAsJsonAsync(
            $"{TasksUrl}/{task.Id}/status",
            new UpdateTaskStatusRequest(TaskItemStatus.Completed),
            Json);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await GetAsAdminAsync(task.Id)).Status.Should().Be(TaskItemStatus.Pending);
    }

    [Fact]
    public async Task UpdateStatus_AdminOnUnassignedTask_Returns200()
    {
        var admin = await AdminClientAsync();
        var task = await CreateTaskAsync(Request());

        var response = await admin.PatchAsJsonAsync(
            $"{TasksUrl}/{task.Id}/status",
            new UpdateTaskStatusRequest(TaskItemStatus.InProgress),
            Json);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<TaskDto>(Json))!.Status.Should().Be(TaskItemStatus.InProgress);
    }

    [Fact]
    public async Task UpdateStatus_UserOnUnassignedTask_Returns404AndStatusUnchanged()
    {
        var (_, user) = await CreateUserClientAsync("status-unassigned@example.com");
        var task = await CreateTaskAsync(Request());

        var response = await user.PatchAsJsonAsync(
            $"{TasksUrl}/{task.Id}/status",
            new UpdateTaskStatusRequest(TaskItemStatus.Completed),
            Json);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await GetAsAdminAsync(task.Id)).Status.Should().Be(TaskItemStatus.Pending);
    }

    [Fact]
    public async Task UpdateStatus_UnknownStatusName_Returns400()
    {
        var (owner, ownerClient) = await CreateUserClientAsync("status-invalid@example.com");
        var task = await CreateTaskAsync(Request(assignee: owner));

        var response = await ownerClient.PatchAsync(
            $"{TasksUrl}/{task.Id}/status",
            new StringContent("""{ "status": "Archived" }""", Encoding.UTF8, "application/json"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task DeleteTask_UserOnOwnTask_Returns403AndTaskRemains()
    {
        var (owner, ownerClient) = await CreateUserClientAsync("delete-owner@example.com");
        var task = await CreateTaskAsync(Request(assignee: owner));

        var response = await ownerClient.DeleteAsync($"{TasksUrl}/{task.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ownerClient.GetAsync($"{TasksUrl}/{task.Id}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DeleteTask_Admin_Returns204AndTaskIsGone()
    {
        var admin = await AdminClientAsync();
        var task = await CreateTaskAsync(Request());

        var response = await admin.DeleteAsync($"{TasksUrl}/{task.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await admin.GetAsync($"{TasksUrl}/{task.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteTask_UnknownTask_Returns404()
    {
        var admin = await AdminClientAsync();

        var response = await admin.DeleteAsync($"{TasksUrl}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetCategories_User_ReturnsSeededCategories()
    {
        var (_, user) = await CreateUserClientAsync("categories@example.com");

        var categories = await user.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Json);

        categories!.Select(c => c.Name).Should().Equal("Other", "Personal", "Study", "Work");
    }

    // The test class shares one database, so search tests use a marker no other test's titles contain.
    private static string UniqueMarker() => Guid.NewGuid().ToString("N")[..12];

    // Checks the raw JSON text: deserializing to DateTime would accept a value without the UTC marker.
    private static void ShouldBeUtcTimestamp(JsonElement element, string propertyName)
    {
        var value = element.GetProperty(propertyName).GetString();

        value.Should().EndWith("Z");
        DateTimeOffset.Parse(value!, CultureInfo.InvariantCulture).Offset.Should().Be(TimeSpan.Zero);
    }

    private static SaveTaskRequest Request(Guid? assignee = null, DateOnly? dueDate = null) =>
        new("Integration task", "Details", TaskPriority.High, dueDate, Work, assignee);

    private async Task<HttpClient> AdminClientAsync() =>
        _factory.CreateClientWithToken(await _factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword));

    private async Task<(Guid UserId, HttpClient Client)> CreateUserClientAsync(string email)
    {
        var user = await _factory.CreateUserAsync(email);
        var token = await _factory.LoginAsync(email, ApiFactory.UserPassword);
        return (user.Id, _factory.CreateClientWithToken(token));
    }

    private async Task<TaskDto> CreateTaskAsync(SaveTaskRequest request)
    {
        var response = await (await AdminClientAsync()).PostAsJsonAsync(TasksUrl, request, Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskDto>(Json))!;
    }

    private async Task<TaskDto> GetAsAdminAsync(Guid taskId) =>
        (await (await AdminClientAsync()).GetFromJsonAsync<TaskDto>($"{TasksUrl}/{taskId}", Json))!;

    /// <summary>
    /// Inserts an already-overdue task straight into the database (the API rejects past due dates on create).
    /// </summary>
    private async Task<Guid> InsertTaskDirectlyAsync(DateOnly dueDate)
    {
        var creator = await _factory.CreateUserAsync($"creator-{Guid.NewGuid():N}@example.com");

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var task = new TaskItem("Overdue task", null, TaskPriority.Medium, dueDate, Work, null, creator.Id, DateTime.UtcNow.AddDays(-30));
        context.Tasks.Add(task);
        await context.SaveChangesAsync();
        return task.Id;
    }

    private static async Task ShouldBeValidationErrorAsync(HttpResponseMessage response, string field, string message)
    {
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("errors").GetProperty(field)[0].GetString().Should().Be(message);
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
    }
}
