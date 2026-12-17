using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Domain.Constants;

namespace TaskManagement.UnitTests.Api.Integration;

public class UsersEndpointsTests : IClassFixture<ApiFactory>
{
    private const string UsersUrl = "/api/users";
    private const string MeUrl = "/api/users/me";

    private readonly ApiFactory _factory;

    public UsersEndpointsTests(ApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

    [Fact]
    public async Task GetUsers_NoToken_Returns401ProblemDetails()
    {
        var response = await _factory.CreateClient().GetAsync(UsersUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");
    }

    [Fact]
    public async Task GetUsers_NoTokenAndClientAcceptsOnlyHtml_StillReturnsProblemDetails()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Accept", "text/html");

        var response = await client.GetAsync(UsersUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");
    }

    [Theory]
    [InlineData("application/json", "application/problem+json")]
    [InlineData("text/html", "text/plain")]
    public async Task UnknownRoute_ValidToken_Returns404InFormatTheClientAccepts(string accept, string expectedMediaType)
    {
        ArgumentNullException.ThrowIfNull(accept);
        ArgumentNullException.ThrowIfNull(expectedMediaType);

        var token = await _factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        var client = _factory.CreateClientWithToken(token);
        client.DefaultRequestHeaders.Add("Accept", accept);

        var response = await client.GetAsync("/api/does-not-exist");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (response.Content.Headers.ContentType?.MediaType).Should().Be(expectedMediaType);
    }

    [Fact]
    public async Task GetUsers_UserToken_Returns403ProblemDetails()
    {
        var token = await _factory.CreateUserAndLoginAsync("plain-user@example.com");

        var response = await _factory.CreateClientWithToken(token).GetAsync(UsersUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");
    }

    [Fact]
    public async Task GetUsers_AdminToken_Returns200WithOnlyIdNameAndEmail()
    {
        var token = await _factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var response = await _factory.CreateClientWithToken(token).GetAsync(UsersUrl);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("page").GetInt32().Should().Be(1);
        body.GetProperty("pageSize").GetInt32().Should().Be(20);
        var items = body.GetProperty("items").EnumerateArray().ToList();
        items.Should().NotBeEmpty();
        items.Should().AllSatisfy(item =>
            item.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("id", "name", "email"));
    }

    [Fact]
    public async Task GetUsers_PageSizeAboveMaximum_Returns400()
    {
        var token = await _factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var response = await _factory.CreateClientWithToken(token).GetAsync($"{UsersUrl}?pageSize=101");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(PaginationQuery.MaxPage, HttpStatusCode.OK)]
    [InlineData(PaginationQuery.MaxPage + 1, HttpStatusCode.BadRequest)]
    [InlineData(int.MaxValue, HttpStatusCode.BadRequest)]
    public async Task GetUsers_PageAtOrAboveMaximum_NeverOverflowsTheRowOffset(int page, HttpStatusCode expected)
    {
        var token = await _factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var response = await _factory.CreateClientWithToken(token)
            .GetAsync($"{UsersUrl}?page={page}&pageSize={PaginationQuery.MaxPageSize}");

        response.StatusCode.Should().Be(expected);
        if (expected == HttpStatusCode.OK)
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("items").GetArrayLength().Should().Be(0);
        }
    }

    [Fact]
    public async Task GetCurrentUser_NoToken_Returns401()
    {
        var response = await _factory.CreateClient().GetAsync(MeUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetCurrentUser_ValidToken_ReturnsUserFromToken()
    {
        var token = await _factory.CreateUserAndLoginAsync("me@example.com");

        var response = await _factory.CreateClientWithToken(token).GetAsync(MeUrl);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var user = (await response.Content.ReadFromJsonAsync<UserDto>()).Should().BeOfType<UserDto>().Subject;
        user.Email.Should().Be("me@example.com");
        user.Role.Should().Be(Roles.User);
    }

    [Fact]
    public async Task GetCurrentUser_ExpiredToken_Returns401()
    {
        var token = CreateToken(ApiFactory.SigningKey, Roles.User, expires: DateTime.UtcNow.AddMinutes(-1));

        var response = await _factory.CreateClientWithToken(token).GetAsync(MeUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetUsers_AdminRoleTokenSignedWithWrongKey_Returns401()
    {
        var forged = CreateToken("a-different-signing-key-that-is-also-32-bytes!!", Roles.Admin, DateTime.UtcNow.AddMinutes(30));

        var response = await _factory.CreateClientWithToken(forged).GetAsync(UsersUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static string CreateToken(string signingKey, string role, DateTime expires) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = ApiFactory.Issuer,
            Audience = ApiFactory.Audience,
            IssuedAt = expires.AddMinutes(-60),
            NotBefore = expires.AddMinutes(-60),
            Expires = expires,
            Claims = new Dictionary<string, object>
            {
                [AppClaimTypes.UserId] = Guid.NewGuid().ToString(),
                [AppClaimTypes.Role] = role,
            },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                SecurityAlgorithms.HmacSha256),
        });
}
