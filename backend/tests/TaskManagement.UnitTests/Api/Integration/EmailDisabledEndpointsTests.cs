using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Profile;

namespace TaskManagement.UnitTests.Api.Integration;

/// <summary>
/// The API with email turned off: no SMTP host and no front-end address. It must start, keep the
/// account-neutral password reset answer, and tell a signed-in user that the email change link cannot be sent.
/// </summary>
public class EmailDisabledEndpointsTests : IClassFixture<EmailDisabledEndpointsTests.EmailDisabledApiFactory>
{
    private readonly EmailDisabledApiFactory _factory;

    public EmailDisabledEndpointsTests(EmailDisabledApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

    [Fact]
    public async Task ForgotPassword_EmailTurnedOff_Returns202ForKnownAndUnknownEmailAndSendsNothing()
    {
        await _factory.CreateUserAsync("email-off-reset@example.com");
        var client = _factory.CreateClient();

        var known = await client.PostAsJsonAsync(
            "/api/auth/forgot-password",
            new ForgotPasswordRequest("email-off-reset@example.com"));
        var unknown = await client.PostAsJsonAsync(
            "/api/auth/forgot-password",
            new ForgotPasswordRequest("email-off-nobody@example.com"));

        known.StatusCode.Should().Be(HttpStatusCode.Accepted);
        unknown.StatusCode.Should().Be(HttpStatusCode.Accepted);
        _factory.Emails.Sent.Should().BeEmpty();
        _factory.Emails.Failed.Should().BeEmpty();
    }

    [Fact]
    public async Task RequestEmailChange_EmailTurnedOff_Returns503AndKeepsTheEmail()
    {
        var token = await _factory.CreateUserAndLoginAsync("email-off-change@example.com");
        var client = _factory.CreateClientWithToken(token);

        var response = await client.PostAsJsonAsync(
            "/api/profile/email",
            new ChangeEmailRequest("email-off-new@example.com", ApiFactory.UserPassword));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");
        (await client.GetFromJsonAsync<ProfileDto>("/api/profile"))!.Email.Should().Be("email-off-change@example.com");
        _factory.Emails.Sent.Should().BeEmpty();
    }

    public sealed class EmailDisabledApiFactory : ApiFactory
    {
        protected override string SmtpHost => string.Empty;

        protected override string AccountEmailsFrontendBaseUrl => string.Empty;
    }
}
