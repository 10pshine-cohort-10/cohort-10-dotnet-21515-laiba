using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Interfaces;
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
    public async Task GetUsers_AdminToken_Returns200WithOnlyIdNameEmailRoleAndAvatar()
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
            item.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("id", "name", "email", "role", "avatarUrl"));
    }

    [Fact]
    public async Task GetUsers_RoleUser_ReturnsOnlyUserRoleAccounts()
    {
        var user = await _factory.CreateUserAsync("role-filter-user@example.com");
        var token = await _factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var page = await _factory.CreateClientWithToken(token)
            .GetFromJsonAsync<PagedResult<UserSummaryDto>>($"{UsersUrl}?role={Roles.User}&pageSize=100");

        page!.Items.Should().Contain(u => u.Id == user.Id)
            .And.OnlyContain(u => u.Role == Roles.User)
            .And.NotContain(u => u.Email == ApiFactory.AdminEmail);
        page.TotalCount.Should().Be(page.Items.Count);
    }

    [Fact]
    public async Task GetUsers_RoleAdmin_ReturnsOnlyAdmins()
    {
        var token = await _factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var page = await _factory.CreateClientWithToken(token)
            .GetFromJsonAsync<PagedResult<UserSummaryDto>>($"{UsersUrl}?role={Roles.Admin}&pageSize=100");

        page!.Items.Should().ContainSingle().Which.Email.Should().Be(ApiFactory.AdminEmail);
    }

    [Fact]
    public async Task GetUsers_UnknownRole_Returns400WithRoleError()
    {
        var token = await _factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var response = await _factory.CreateClientWithToken(token).GetAsync($"{UsersUrl}?role=Owner");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("errors").GetProperty(nameof(UserQuery.Role))[0].GetString()
            .Should().Be(ErrorMessages.InvalidRole);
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

    // The session tests below sign tokens with the API's own key, so only the session stamp check can reject them.

    [Fact]
    public async Task GetUsers_ResignedAdminTokenWithCurrentSessionStamp_Returns200()
    {
        var claims = await AdminSessionClaimsAsync();

        var response = await _factory.CreateClientWithToken(SignToken(claims)).GetAsync(UsersUrl);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetUsers_AdminTokenWithoutSessionStamp_Returns401()
    {
        var claims = await AdminSessionClaimsAsync();
        claims.Remove(AppClaimTypes.SessionStamp);

        var response = await _factory.CreateClientWithToken(SignToken(claims)).GetAsync(UsersUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-session-stamp")]
    public async Task GetUsers_AdminTokenWithInvalidSessionStamp_Returns401(string stamp)
    {
        ArgumentNullException.ThrowIfNull(stamp);

        var claims = await AdminSessionClaimsAsync();
        claims[AppClaimTypes.SessionStamp] = stamp;

        var response = await _factory.CreateClientWithToken(SignToken(claims)).GetAsync(UsersUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetUsers_AdminTokenWithAnotherUsersSessionStamp_Returns401()
    {
        var userToken = await _factory.CreateUserAndLoginAsync("session-other-user@example.com");
        var claims = await AdminSessionClaimsAsync();
        claims[AppClaimTypes.SessionStamp] = ReadSessionClaims(userToken)[AppClaimTypes.SessionStamp];

        var response = await _factory.CreateClientWithToken(SignToken(claims)).GetAsync(UsersUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-user-id")]
    [InlineData("6f1c2b8e-3d4a-4f5b-9c6d-7e8f9a0b1c2d")]
    public async Task GetUsers_AdminSessionStampWithMissingOrUnknownUserId_Returns401(string? userId)
    {
        var claims = await AdminSessionClaimsAsync();
        claims.Remove(AppClaimTypes.UserId);
        if (userId is not null)
        {
            claims[AppClaimTypes.UserId] = userId;
        }

        var response = await _factory.CreateClientWithToken(SignToken(claims)).GetAsync(UsersUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetUsers_AdminTokenIssuedBeforeDemotion_Returns401()
    {
        var user = await _factory.CreateUserAsync("session-demoted@example.com");
        await UseIdentityAsync(identity => identity.ChangeRoleAsync(user.Id, Roles.Admin, CancellationToken.None));
        var adminToken = await _factory.LoginAsync("session-demoted@example.com", ApiFactory.UserPassword);
        (await _factory.CreateClientWithToken(adminToken).GetAsync(UsersUrl)).StatusCode
            .Should().Be(HttpStatusCode.OK);

        await UseIdentityAsync(identity => identity.ChangeRoleAsync(user.Id, Roles.User, CancellationToken.None));
        var response = await _factory.CreateClientWithToken(adminToken).GetAsync(UsersUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetCurrentUser_TokenIssuedBeforePasswordChange_Returns401()
    {
        var user = await _factory.CreateUserAsync("session-password@example.com");
        var oldToken = await _factory.LoginAsync("session-password@example.com", ApiFactory.UserPassword);

        await UseIdentityAsync(identity => identity.ChangePasswordAsync(
            user.Id, ApiFactory.UserPassword, "N3w!Passw0rd", CancellationToken.None));
        var response = await _factory.CreateClientWithToken(oldToken).GetAsync(MeUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetCurrentUser_TokenIssuedBeforeEmailChange_Returns401()
    {
        const string NewEmail = "session-email-new@example.com";
        var user = await _factory.CreateUserAsync("session-email-old@example.com");
        var oldToken = await _factory.LoginAsync("session-email-old@example.com", ApiFactory.UserPassword);

        await UseIdentityAsync(async identity =>
        {
            var token = await identity.CreateEmailChangeTokenAsync(user.Id, NewEmail, CancellationToken.None);
            (await identity.ConfirmEmailChangeAsync(user.Id, NewEmail, token.Token, CancellationToken.None))
                .Should().BeTrue();
        });
        var response = await _factory.CreateClientWithToken(oldToken).GetAsync(MeUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<Dictionary<string, object>> AdminSessionClaimsAsync() =>
        ReadSessionClaims(await _factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword));

    private async Task UseIdentityAsync(Func<IIdentityService, Task> action)
    {
        using var scope = _factory.Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<IIdentityService>());
    }

    private static Dictionary<string, object> ReadSessionClaims(string token)
    {
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);
        return new[] { AppClaimTypes.UserId, AppClaimTypes.Email, AppClaimTypes.Role, AppClaimTypes.SessionStamp }
            .ToDictionary(type => type, type => (object)jwt.GetClaim(type).Value);
    }

    private static string CreateToken(string signingKey, string role, DateTime expires) =>
        SignToken(
            new Dictionary<string, object>
            {
                [AppClaimTypes.UserId] = Guid.NewGuid().ToString(),
                [AppClaimTypes.Role] = role,
            },
            signingKey,
            expires);

    private static string SignToken(
        Dictionary<string, object> claims,
        string signingKey = ApiFactory.SigningKey,
        DateTime? expires = null)
    {
        var expiresAt = expires ?? DateTime.UtcNow.AddMinutes(30);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = ApiFactory.Issuer,
            Audience = ApiFactory.Audience,
            IssuedAt = expiresAt.AddMinutes(-60),
            NotBefore = expiresAt.AddMinutes(-60),
            Expires = expiresAt,
            Claims = claims,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                SecurityAlgorithms.HmacSha256),
        });
    }
}
