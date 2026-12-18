using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.DTOs.Auth;

namespace TaskManagement.UnitTests.Api.Integration;

/// <summary>
/// Each test uses its own client addresses, because the limiter's state lives as long as the shared factory.
/// </summary>
public class AuthRateLimitTests : IClassFixture<AuthRateLimitTests.RateLimitedApiFactory>
{
    private const string LoginUrl = "/api/auth/login";
    private const string RegisterUrl = "/api/auth/register";
    private const int PermitLimit = 3;

    private readonly RateLimitedApiFactory _factory;

    public AuthRateLimitTests(RateLimitedApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

    [Fact]
    public async Task Login_LimitExceeded_Returns429ProblemDetailsWithRetryAfter()
    {
        var client = CreateClient("203.0.113.1");
        await UseAllPermitsAsync(client);

        var response = await AttemptLoginAsync(client);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");
        (response.Headers.RetryAfter?.Delta).Should().BePositive();
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("status").GetInt32().Should().Be(429);
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_LimitExceeded_RejectsCorrectCredentialsToo()
    {
        var client = CreateClient("203.0.113.2");
        await UseAllPermitsAsync(client);

        var response = await client.PostAsJsonAsync(
            LoginUrl,
            new LoginRequest(ApiFactory.AdminEmail, ApiFactory.AdminPassword));

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Login_LimitExceededByAnotherAddress_IsNotLimited()
    {
        await UseAllPermitsAsync(CreateClient("203.0.113.3"));

        var response = await AttemptLoginAsync(CreateClient("203.0.113.4"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_ForgedForwardedForHeader_DoesNotBypassLimit()
    {
        var client = CreateClient("203.0.113.5");
        await UseAllPermitsAsync(client);
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.1");

        var response = await AttemptLoginAsync(client);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Theory]
    [InlineData("::ffff:203.0.113.6", "203.0.113.6", HttpStatusCode.TooManyRequests)]
    [InlineData("2001:db8:0:1::1", "2001:db8:0:1::2", HttpStatusCode.TooManyRequests)]
    [InlineData("2001:db8:0:2::1", "2001:db8:0:3::1", HttpStatusCode.Unauthorized)]
    public async Task Login_SecondAddress_SharesLimitOnlyWithinSameClientNetwork(
        string firstAddress,
        string secondAddress,
        HttpStatusCode expected)
    {
        ArgumentNullException.ThrowIfNull(firstAddress);
        ArgumentNullException.ThrowIfNull(secondAddress);

        await UseAllPermitsAsync(CreateClient(firstAddress));

        var response = await AttemptLoginAsync(CreateClient(secondAddress));

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task OtherEndpoints_LoginLimitExceeded_AreNotLimited()
    {
        var client = CreateClient("203.0.113.7");
        await UseAllPermitsAsync(client);
        (await AttemptLoginAsync(client)).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);

        var health = await client.GetAsync("/health");
        var register = await client.PostAsJsonAsync(
            RegisterUrl,
            new RegisterRequest("Jane", "not-limited@example.com", ApiFactory.UserPassword));

        health.StatusCode.Should().Be(HttpStatusCode.OK);
        register.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Register_LimitExceeded_Returns429WithRetryAfterAndLoginStaysAvailable()
    {
        var client = CreateClient("203.0.113.8");
        var invalidRequest = new RegisterRequest(string.Empty, string.Empty, string.Empty);
        for (var attempt = 0; attempt < PermitLimit; attempt++)
        {
            var allowed = await client.PostAsJsonAsync(RegisterUrl, invalidRequest);
            allowed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        var response = await client.PostAsJsonAsync(RegisterUrl, invalidRequest);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");
        (response.Headers.RetryAfter?.Delta).Should().BePositive();
        (await AttemptLoginAsync(client)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static async Task UseAllPermitsAsync(HttpClient client)
    {
        for (var attempt = 0; attempt < PermitLimit; attempt++)
        {
            (await AttemptLoginAsync(client)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }

    private static Task<HttpResponseMessage> AttemptLoginAsync(HttpClient client) =>
        client.PostAsJsonAsync(LoginUrl, new LoginRequest("nobody@example.com", "Wr0ng!Pass"));

    private HttpClient CreateClient(string address)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(RemoteAddressFilter.HeaderName, address);
        return client;
    }

    /// <summary>
    /// Low login and registration limits, with the connection address chosen per request.
    /// </summary>
    public sealed class RateLimitedApiFactory : ApiFactory
    {
        protected override int LoginPermitLimit => PermitLimit;

        protected override int RegisterPermitLimit => PermitLimit;

        protected override void ConfigureTestServices(IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddSingleton<IStartupFilter, RemoteAddressFilter>();
        }
    }

    /// <summary>
    /// The test server has no network connection, so this sets the remote address from a test-only header.
    /// </summary>
    private sealed class RemoteAddressFilter : IStartupFilter
    {
        public const string HeaderName = "X-Test-Remote-Address";

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            ArgumentNullException.ThrowIfNull(next);

            return app =>
            {
                app.Use((context, nextMiddleware) =>
                {
                    if (IPAddress.TryParse(context.Request.Headers[HeaderName], out var address))
                    {
                        context.Connection.RemoteIpAddress = address;
                    }

                    return nextMiddleware(context);
                });
                next(app);
            };
        }
    }
}
