using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using TaskManagement.Application.DTOs.Auth;

namespace TaskManagement.UnitTests.Api.Integration;

public class AccountSecurityRateLimitTests : IClassFixture<AccountSecurityRateLimitTests.LimitedApiFactory>
{
    private readonly LimitedApiFactory _factory;

    public AccountSecurityRateLimitTests(LimitedApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

    [Fact]
    public async Task ForgotPassword_LimitExceeded_Returns429()
    {
        var client = _factory.CreateClient();
        for (var i = 0; i < LimitedApiFactory.PermitLimit; i++)
        {
            (await client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest("a@example.com")))
                .StatusCode.Should().Be(HttpStatusCode.Accepted);
        }

        var response = await client.PostAsJsonAsync(
            "/api/auth/reset-password",
            new ResetPasswordRequest(Guid.NewGuid(), "token", "N3w!Password"));

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    public sealed class LimitedApiFactory : ApiFactory
    {
        public const int PermitLimit = 2;

        protected override int AccountSecurityPermitLimit => PermitLimit;
    }
}
