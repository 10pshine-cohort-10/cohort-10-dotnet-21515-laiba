using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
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
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_ValidRequest_Returns201WithUserRole()
    {
        var response = await _client.PostAsJsonAsync(RegisterUrl, new RegisterRequest("Jane", "register-ok@example.com", Password));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var user = (await response.Content.ReadFromJsonAsync<UserDto>()).Should().BeOfType<UserDto>().Subject;
        user.Email.Should().Be("register-ok@example.com");
        user.Role.Should().Be(Roles.User);
    }

    [Fact]
    public async Task Register_RequestContainsAdminRole_StillCreatesUserAccount()
    {
        const string email = "wants-admin@example.com";
        var payload = new { name = "Mallory", email, password = Password, role = Roles.Admin };

        var response = await _client.PostAsJsonAsync(RegisterUrl, payload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var user = (await response.Content.ReadFromJsonAsync<UserDto>()).Should().BeOfType<UserDto>().Subject;
        user.Role.Should().Be(Roles.User);

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var stored = (await userManager.FindByEmailAsync(email)).Should().BeOfType<ApplicationUser>().Subject;
        (await userManager.GetRolesAsync(stored)).Should().Equal(Roles.User);
    }

    [Fact]
    public async Task Register_FirstAccountWhenNoAdminExists_StillGetsUserRole()
    {
        await using var factory = new NoAdminApiFactory();

        var response = await factory.CreateClient()
            .PostAsJsonAsync(RegisterUrl, new RegisterRequest("First", "first@example.com", Password));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        (await userManager.Users.CountAsync()).Should().Be(1);
        (await userManager.GetUsersInRoleAsync(Roles.Admin)).Should().BeEmpty();
        (await userManager.GetUsersInRoleAsync(Roles.User)).Should().ContainSingle();
    }

    [Theory]
    [InlineData("a/b@example.com")]
    [InlineData("o'neil@example.com")]
    public async Task Register_EmailContainsValidSymbol_CreatesAccountThatCanLogIn(string email)
    {
        ArgumentNullException.ThrowIfNull(email);

        var register = await _client.PostAsJsonAsync(RegisterUrl, new RegisterRequest("Jane", email, Password));
        var login = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest(email, Password));

        register.StatusCode.Should().Be(HttpStatusCode.Created);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Register_EmailContainsMarkup_Returns400()
    {
        var response = await _client.PostAsJsonAsync(RegisterUrl, new RegisterRequest("Jane", "<b>@example.com", Password));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_InvalidRequestAndClientAcceptsOnlyHtml_StillReturnsFieldErrors()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, RegisterUrl);
        request.Headers.Add("Accept", "text/html");
        request.Content = JsonContent.Create(new RegisterRequest("Jane", "not-an-email", Password));

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await ReadProblemAsync(response);
        problem.GetProperty("errors").GetProperty("Email").GetArrayLength().Should().BeGreaterThan(0);
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Register_MalformedJson_Returns400WithProblemDetailsBodyAsJson()
    {
        using var content = new StringContent("{ not json", Encoding.UTF8, "application/json");

        var response = await _client.PostAsync(RegisterUrl, content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("status").GetInt32().Should().Be(400);
        problem.GetProperty("errors").EnumerateObject().Should().NotBeEmpty();
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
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
        var body = (await response.Content.ReadFromJsonAsync<LoginResponse>()).Should().BeOfType<LoginResponse>().Subject;
        body.TokenType.Should().Be("Bearer");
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
        ArgumentNullException.ThrowIfNull(response);

        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    private static string WithoutTraceId(JsonElement problem) =>
        string.Join('|', problem.EnumerateObject()
            .Where(p => p.Name != "traceId")
            .Select(p => $"{p.Name}={p.Value.GetRawText()}"));

    private sealed class NoAdminApiFactory : ApiFactory
    {
        protected override void ConfigureTestServices(IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddSingleton(Options.Create(new AdminSeedOptions()));
        }
    }
}
