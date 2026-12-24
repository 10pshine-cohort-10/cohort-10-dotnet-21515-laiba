using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;

namespace TaskManagement.UnitTests.Api.Integration;

public partial class AccountRecoveryEndpointsTests : IClassFixture<ApiFactory>
{
    private const string ForgotUrl = "/api/auth/forgot-password";
    private const string ResetUrl = "/api/auth/reset-password";
    private const string NewPassword = "N3w!Password";

    private readonly ApiFactory _factory;

    public AccountRecoveryEndpointsTests(ApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

    [Fact]
    public async Task ForgotPassword_KnownAndUnknownEmail_ReturnTheSameResponse()
    {
        await _factory.CreateUserAsync("recovery-known@example.com");
        var client = _factory.CreateClient();

        var known = await client.PostAsJsonAsync(ForgotUrl, new ForgotPasswordRequest("recovery-known@example.com"));
        var unknown = await client.PostAsJsonAsync(ForgotUrl, new ForgotPasswordRequest("recovery-nobody@example.com"));

        known.StatusCode.Should().Be(HttpStatusCode.Accepted);
        unknown.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await known.Content.ReadAsStringAsync()).Should().Be(await unknown.Content.ReadAsStringAsync());
        await _factory.Emails.WaitForEmailToAsync("recovery-known@example.com");
        _factory.Emails.Sent.Should().NotContain(m => m.To == "recovery-nobody@example.com");
    }

    [Fact]
    public async Task ForgotPassword_ForgedHostHeader_LinkStillUsesConfiguredFrontend()
    {
        await _factory.CreateUserAsync("recovery-host@example.com");
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Host = "attacker.example";

        await client.PostAsJsonAsync(ForgotUrl, new ForgotPasswordRequest("recovery-host@example.com"));

        var email = await _factory.Emails.WaitForEmailToAsync("recovery-host@example.com");
        email.TextBody.Should().Contain($"{ApiFactory.FrontendOrigin}/reset-password#").And.NotContain("attacker");
    }

    [Fact]
    public async Task ResetPassword_LinkFromEmail_SetsPasswordOnceAndRejectsReuse()
    {
        await _factory.CreateUserAsync("recovery-reset@example.com");
        var (userId, token) = await RequestResetAsync("recovery-reset@example.com");
        var client = _factory.CreateClient();

        var first = await client.PostAsJsonAsync(ResetUrl, new ResetPasswordRequest(userId, token, NewPassword));
        var reuse = await client.PostAsJsonAsync(ResetUrl, new ResetPasswordRequest(userId, token, "An0ther!Pass"));

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        reuse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await reuse.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("errors").GetProperty(nameof(ResetPasswordRequest.Token))[0].GetString()
            .Should().Be(ErrorMessages.InvalidOrExpiredLink);
        await _factory.LoginAsync("recovery-reset@example.com", NewPassword);
    }

    [Fact]
    public async Task ResetPassword_EndsSessionsOpenedBeforeTheReset()
    {
        var oldToken = await _factory.CreateUserAndLoginAsync("recovery-sessions@example.com");
        var (userId, token) = await RequestResetAsync("recovery-sessions@example.com");

        await _factory.CreateClient().PostAsJsonAsync(ResetUrl, new ResetPasswordRequest(userId, token, NewPassword));

        (await _factory.CreateClientWithToken(oldToken).GetAsync("/api/users/me"))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ResetPassword_MadeUpToken_Returns400()
    {
        var user = await _factory.CreateUserAsync("recovery-fake@example.com");

        var response = await _factory.CreateClient()
            .PostAsJsonAsync(ResetUrl, new ResetPasswordRequest(user.Id, "made-up-token", NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await _factory.LoginAsync("recovery-fake@example.com", ApiFactory.UserPassword);
    }

    [Fact]
    public async Task ResetPassword_WeakPassword_Returns400OnNewPasswordAndLinkStillWorks()
    {
        await _factory.CreateUserAsync("recovery-weak@example.com");
        var (userId, token) = await RequestResetAsync("recovery-weak@example.com");
        var client = _factory.CreateClient();

        var weak = await client.PostAsJsonAsync(ResetUrl, new ResetPasswordRequest(userId, token, "alllowercase1"));
        var strong = await client.PostAsJsonAsync(ResetUrl, new ResetPasswordRequest(userId, token, NewPassword));

        weak.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await weak.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors")
            .TryGetProperty(nameof(ResetPasswordRequest.NewPassword), out _).Should().BeTrue();
        strong.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ForgotPassword_SmtpServerDown_StillReturnsTheGenericResponse()
    {
        await _factory.CreateUserAsync("recovery-smtp-down@example.com");
        _factory.Emails.Fail = true;
        try
        {
            var response = await _factory.CreateClient()
                .PostAsJsonAsync(ForgotUrl, new ForgotPasswordRequest("recovery-smtp-down@example.com"));

            response.StatusCode.Should().Be(HttpStatusCode.Accepted);

            // Delivery happens in the background: keep the server "down" until the attempt has really failed.
            var failed = await _factory.Emails.WaitForFailedEmailToAsync("recovery-smtp-down@example.com");
            failed.Subject.Should().Contain("Reset");
            _factory.Emails.Sent.Should().NotContain(m => m.To == "recovery-smtp-down@example.com");
        }
        finally
        {
            _factory.Emails.Fail = false;
        }
    }

    [Fact]
    public async Task ForgotPassword_InvalidEmail_Returns400()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync(ForgotUrl, new ForgotPasswordRequest("nope"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<(Guid UserId, string Token)> RequestResetAsync(string email)
    {
        await _factory.CreateClient().PostAsJsonAsync(ForgotUrl, new ForgotPasswordRequest(email));
        var message = await _factory.Emails.WaitForEmailToAsync(email);
        var match = ResetLink().Match(message.TextBody);
        match.Success.Should().BeTrue();
        return (Guid.Parse(match.Groups["userId"].Value), Uri.UnescapeDataString(match.Groups["token"].Value));
    }

    [GeneratedRegex(@"/reset-password#userId=(?<userId>[^&]+)&token=(?<token>\S+)")]
    private static partial Regex ResetLink();
}
