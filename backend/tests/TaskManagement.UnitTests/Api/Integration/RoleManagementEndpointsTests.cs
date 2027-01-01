using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Domain.Constants;

namespace TaskManagement.UnitTests.Api.Integration;

public class RoleManagementEndpointsTests : IClassFixture<ApiFactory>
{
    private const string MeUrl = "/api/users/me";
    private const string UsersUrl = "/api/users";

    private readonly ApiFactory _factory;

    public RoleManagementEndpointsTests(ApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

    [Fact]
    public async Task ChangeRole_NoToken_Returns401()
    {
        var user = await _factory.CreateUserAsync("role-anon-target@example.com");

        var response = await _factory.CreateClient().PutAsJsonAsync(RoleUrl(user.Id), new ChangeRoleRequest(Roles.Admin));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ChangeRole_UserToken_Returns403AndRoleIsUnchanged()
    {
        var token = await _factory.CreateUserAndLoginAsync("role-self-promoter@example.com");
        var me = await _factory.CreateClientWithToken(token).GetFromJsonAsync<UserDto>(MeUrl);

        var response = await _factory.CreateClientWithToken(token)
            .PutAsJsonAsync(RoleUrl(me!.Id), new ChangeRoleRequest(Roles.Admin));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var after = await _factory.CreateClientWithToken(token).GetFromJsonAsync<UserDto>(MeUrl);
        after!.Role.Should().Be(Roles.User);
    }

    [Fact]
    public async Task ChangeRole_AdminPromotesUser_UserMustSignInAgainAndThenHasAdminAccess()
    {
        var oldUserToken = await _factory.CreateUserAndLoginAsync("role-promoted@example.com");
        var user = await _factory.CreateClientWithToken(oldUserToken).GetFromJsonAsync<UserDto>(MeUrl);
        var admin = await AdminClientAsync();

        var response = await admin.PutAsJsonAsync(RoleUrl(user!.Id), new ChangeRoleRequest(Roles.Admin));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("role").GetString().Should().Be(Roles.Admin);
        body.EnumerateObject().Select(p => p.Name)
            .Should().BeEquivalentTo("id", "name", "email", "role", "avatarUrl");
        (await _factory.CreateClientWithToken(oldUserToken).GetAsync(MeUrl))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var newToken = await _factory.LoginAsync("role-promoted@example.com", ApiFactory.UserPassword);
        (await _factory.CreateClientWithToken(newToken).GetAsync(UsersUrl))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ChangeRole_AdminDemotesAnotherAdmin_DemotedAdminLosesAdminAccessAtOnce()
    {
        var user = await _factory.CreateUserAsync("role-demoted@example.com");
        var admin = await AdminClientAsync();
        await admin.PutAsJsonAsync(RoleUrl(user.Id), new ChangeRoleRequest(Roles.Admin));
        var demotedAdminToken = await _factory.LoginAsync("role-demoted@example.com", ApiFactory.UserPassword);

        var response = await admin.PutAsJsonAsync(RoleUrl(user.Id), new ChangeRoleRequest(Roles.User));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await _factory.CreateClientWithToken(demotedAdminToken).GetAsync(UsersUrl))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var newToken = await _factory.LoginAsync("role-demoted@example.com", ApiFactory.UserPassword);
        (await _factory.CreateClientWithToken(newToken).GetAsync(UsersUrl))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ChangeRole_UnknownRole_Returns400WithRoleError()
    {
        var user = await _factory.CreateUserAsync("role-bad-role@example.com");
        var admin = await AdminClientAsync();

        var response = await admin.PutAsJsonAsync(RoleUrl(user.Id), new ChangeRoleRequest("Owner"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("errors").GetProperty(nameof(ChangeRoleRequest.Role))[0].GetString()
            .Should().Be(ErrorMessages.InvalidRole);
    }

    [Fact]
    public async Task ChangeRole_UnknownUser_Returns404()
    {
        var admin = await AdminClientAsync();

        var response = await admin.PutAsJsonAsync(RoleUrl(Guid.NewGuid()), new ChangeRoleRequest(Roles.Admin));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ChangeRole_OnlyAdminDemotesThemselves_Returns409AndStaysAdmin()
    {
        // A factory of its own, so the seeded Admin is certainly the only one.
        using var factory = new ApiFactory();
        var token = await factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        var client = factory.CreateClientWithToken(token);
        var me = await client.GetFromJsonAsync<UserDto>(MeUrl);

        var response = await client.PutAsJsonAsync(RoleUrl(me!.Id), new ChangeRoleRequest(Roles.User));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("detail").GetString().Should().Be(ErrorMessages.LastAdmin);
        (await client.GetFromJsonAsync<UserDto>(MeUrl))!.Role.Should().Be(Roles.Admin);
    }

    [Fact]
    public async Task GetUsers_Search_ReturnsMatchingUsersOnly()
    {
        await _factory.CreateUserAsync("searchable-zephyr@example.com");
        var admin = await AdminClientAsync();

        var page = await admin.GetFromJsonAsync<PagedResult<UserSummaryDto>>($"{UsersUrl}?search=ZEPHYR");

        page!.Items.Should().ContainSingle().Which.Email.Should().Be("searchable-zephyr@example.com");
    }

    private static string RoleUrl(Guid userId) => $"{UsersUrl}/{userId}/role";

    private async Task<HttpClient> AdminClientAsync() =>
        _factory.CreateClientWithToken(await _factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword));
}
