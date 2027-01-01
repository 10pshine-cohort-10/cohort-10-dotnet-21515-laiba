using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskManagement.Application.Constants;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.UnitTests.Api.Integration;

/// <summary>
/// Every bearer token must carry the account's current session stamp. These tests sign tokens with the API's
/// own key, so only the session stamp check can reject them.
/// </summary>
public class SessionStampEndpointsTests : IClassFixture<ApiFactory>
{
    private const string UsersUrl = "/api/users";
    private const string MeUrl = "/api/users/me";

    private readonly ApiFactory _factory;

    public SessionStampEndpointsTests(ApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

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

    private static string SignToken(Dictionary<string, object> claims)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(30);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = ApiFactory.Issuer,
            Audience = ApiFactory.Audience,
            IssuedAt = expiresAt.AddMinutes(-60),
            NotBefore = expiresAt.AddMinutes(-60),
            Expires = expiresAt,
            Claims = claims,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ApiFactory.SigningKey)),
                SecurityAlgorithms.HmacSha256),
        });
    }
}
