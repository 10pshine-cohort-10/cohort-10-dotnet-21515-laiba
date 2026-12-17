using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure.Identity;

namespace TaskManagement.UnitTests.Api.Integration;

public class AuthEndpointsTests : IClassFixture<ApiFactory>
{
    private const string RegisterUrl = "/api/auth/register";
    private const string LoginUrl = "/api/auth/login";
    private const string Password = "Str0ng!Pass";

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public AuthEndpointsTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_ValidRequest_Returns201WithUserRole()
    {
        var response = await _client.PostAsJsonAsync(RegisterUrl, new RegisterRequest("Jane", "register-ok@example.com", Password));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        user!.Email.Should().Be("register-ok@example.com");
        user.Role.Should().Be(Roles.User);
    }

    [Fact]
    public async Task Register_RequestContainsAdminRole_StillCreatesUserAccount()
    {
        const string email = "wants-admin@example.com";
        var payload = new { name = "Mallory", email, password = Password, role = Roles.Admin };

        var response = await _client.PostAsJsonAsync(RegisterUrl, payload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await response.Content.ReadFromJsonAsync<UserDto>())!.Role.Should().Be(Roles.User);

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var stored = await userManager.FindByEmailAsync(email);
        (await userManager.GetRolesAsync(stored!)).Should().Equal(Roles.User);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409ProblemDetails()
    {
        var request = new RegisterRequest("Jane", "duplicate@example.com", Password);
        await _client.PostAsJsonAsync(RegisterUrl, request);

        var response = await _client.PostAsJsonAsync(RegisterUrl, request with { Email = "DUPLICATE@example.com" });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await ReadProblemAsync(response);
        problem.GetProperty("detail").GetString().Should().Be(ErrorMessages.DuplicateEmail);
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Register_WeakPassword_Returns400ValidationProblemDetails()
    {
        var response = await _client.PostAsJsonAsync(RegisterUrl, new RegisterRequest("Jane", "weak@example.com", "alllowercase1!"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await ReadProblemAsync(response);
        problem.GetProperty("errors").GetProperty("Password").GetArrayLength().Should().BeGreaterThan(0);
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_ValidCredentials_Returns200WithBearerToken()
    {
        await _client.PostAsJsonAsync(RegisterUrl, new RegisterRequest("Jane", "login-ok@example.com", Password));

        var response = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest("login-ok@example.com", Password));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        body!.TokenType.Should().Be("Bearer");
        body.AccessToken.Should().NotBeNullOrEmpty();
        body.ExpiresAtUtc.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(60), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Login_UnknownEmailOrWrongPassword_ReturnsIdenticalGeneric401()
    {
        await _client.PostAsJsonAsync(RegisterUrl, new RegisterRequest("Jane", "login-fail@example.com", Password));

        var unknownEmail = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest("nobody@example.com", Password));
        var wrongPassword = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest("login-fail@example.com", "Wr0ng!Pass"));

        unknownEmail.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        wrongPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var first = await ReadProblemAsync(unknownEmail);
        var second = await ReadProblemAsync(wrongPassword);
        first.GetProperty("detail").GetString().Should().Be(ErrorMessages.InvalidCredentials);
        WithoutTraceId(first).Should().Be(WithoutTraceId(second));
    }

    private static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response)
    {
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    private static string WithoutTraceId(JsonElement problem) =>
        string.Join('|', problem.EnumerateObject()
            .Where(p => p.Name != "traceId")
            .Select(p => $"{p.Name}={p.Value.GetRawText()}"));
}
