using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using TaskManagement.Application.DTOs.Auth;

namespace TaskManagement.UnitTests.Api.Integration;

public class CorsTests : IClassFixture<ApiFactory>
{
    private const string TasksUrl = "/api/tasks";

    private readonly ApiFactory _factory;

    public CorsTests(ApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

    [Fact]
    public async Task Preflight_AllowedOrigin_AllowsMethodAndHeadersWithoutCredentials()
    {
        using var request = Preflight(ApiFactory.FrontendOrigin, HttpMethods.Patch);

        using var response = await _factory.CreateClient().SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        HeaderValue(response, HeaderNames.AccessControlAllowOrigin).Should().Be(ApiFactory.FrontendOrigin);
        HeaderValue(response, HeaderNames.AccessControlAllowMethods).Should().Contain(HttpMethods.Patch);
        HeaderValue(response, HeaderNames.AccessControlAllowHeaders)
            .Should().ContainAll(HeaderNames.Authorization, HeaderNames.ContentType);
        response.Headers.Contains(HeaderNames.AccessControlAllowCredentials).Should().BeFalse();
    }

    [Fact]
    public async Task Preflight_UnknownOrigin_IsNotAllowed()
    {
        using var request = Preflight("https://evil.example.test", HttpMethods.Get);

        using var response = await _factory.CreateClient().SendAsync(request);

        response.Headers.Contains(HeaderNames.AccessControlAllowOrigin).Should().BeFalse();
    }

    [Fact]
    public async Task Request_AllowedOriginGetsValidationError_ResponseKeepsCorsHeaders()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(string.Empty, string.Empty)),
        };
        request.Headers.Add(HeaderNames.Origin, ApiFactory.FrontendOrigin);

        using var response = await _factory.CreateClient().SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        HeaderValue(response, HeaderNames.AccessControlAllowOrigin).Should().Be(ApiFactory.FrontendOrigin);
        HeaderValue(response, HeaderNames.AccessControlExposeHeaders).Should().Contain(HeaderNames.RetryAfter);
    }

    [Theory]
    [InlineData("*")]
    [InlineData("http://localhost:5173/")]
    [InlineData("localhost:5173")]
    [InlineData("https://user@frontend.example.test")]
    [InlineData("https://user:secret@frontend.example.test")]
    public void Startup_InvalidAllowedOrigin_FailsToStart(string origin)
    {
        ArgumentNullException.ThrowIfNull(origin);

        using var factory = new CorsOriginApiFactory(origin);

        var act = () => factory.CreateClient();

        act.Should().Throw<Exception>();
    }

    [Theory]
    [InlineData("http://localhost:5173")]
    [InlineData("https://tasks.example.com")]
    [InlineData("https://tasks.example.com:8443")]
    public async Task Startup_ValidAllowedOrigin_StartsAndAllowsThatOrigin(string origin)
    {
        ArgumentNullException.ThrowIfNull(origin);

        using var factory = new CorsOriginApiFactory(origin);
        using var client = factory.CreateClient();
        using var request = Preflight(origin, HttpMethods.Patch);

        using var response = await client.SendAsync(request);

        HeaderValue(response, HeaderNames.AccessControlAllowOrigin).Should().Be(origin);
    }

    private static HttpRequestMessage Preflight(string origin, string method)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, TasksUrl);
        request.Headers.Add(HeaderNames.Origin, origin);
        request.Headers.Add(HeaderNames.AccessControlRequestMethod, method);
        request.Headers.Add(HeaderNames.AccessControlRequestHeaders, "authorization,content-type");
        return request;
    }

    private static string HeaderValue(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : string.Empty;

    private sealed class CorsOriginApiFactory : ApiFactory
    {
        private readonly string _origin;

        public CorsOriginApiFactory(string origin)
        {
            ArgumentNullException.ThrowIfNull(origin);

            _origin = origin;
        }

        protected override string AllowedCorsOrigin => _origin;
    }
}
