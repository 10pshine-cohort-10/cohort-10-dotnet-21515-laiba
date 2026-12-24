using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Constants;
using TaskManagement.UnitTests.Common;

namespace TaskManagement.UnitTests.Api.Integration;

/// <summary>
/// Runs the real API pipeline (authentication, authorization, exception handling) against
/// an in-memory SQLite database. Roles and the Admin account are seeded by the app at startup.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "seeded-admin@example.com";
    public const string AdminPassword = "Adm1n!Pass";
    public const string Issuer = "test-issuer";
    public const string Audience = "test-audience";
    public const string SigningKey = "integration-test-signing-key-at-least-32-bytes!";

    private readonly SqliteConnection _connection = SqliteDatabase.CreateOpenConnection();

    protected virtual string EnvironmentName => Environments.Development;

    // All test requests share one client address, so the limits are high unless a test is about a limit itself.
    protected virtual int LoginPermitLimit => 10_000;

    protected virtual int RegisterPermitLimit => 10_000;

    protected virtual int AccountSecurityPermitLimit => 10_000;

    /// <summary>Emails the API sent; the dispatcher delivers them here instead of to an SMTP server.</summary>
    public RecordingEmailSender Emails { get; } = new();

    public string AvatarRoot { get; } =
        Path.Combine(Path.GetTempPath(), "taskmanagement-tests", "avatars", Guid.NewGuid().ToString("N"));

    public const string FrontendOrigin = "https://frontend.example.test";

    protected virtual string AllowedCorsOrigin => FrontendOrigin;

    // Email is on (an SMTP host is set) unless a test turns it off; Emails replaces the SMTP sender either way.
    protected virtual string SmtpHost => "smtp.example.test";

    protected virtual string AccountEmailsFrontendBaseUrl => FrontendOrigin;

    public const string UserPassword = "Str0ng!Pass";

    public async Task<string> CreateUserAndLoginAsync(string email)
    {
        ArgumentNullException.ThrowIfNull(email);

        await CreateUserAsync(email);
        return await LoginAsync(email, UserPassword);
    }

    public async Task<UserDto> CreateUserAsync(string email)
    {
        ArgumentNullException.ThrowIfNull(email);

        using var scope = Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IIdentityService>()
            .CreateUserAsync("Test User", email, UserPassword, Roles.User, CancellationToken.None);
    }

    public async Task<string> LoginAsync(string email, string password)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(password);

        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return body?.AccessToken ?? throw new InvalidOperationException("The login response had no body.");
    }

    public HttpClient CreateClientWithToken(string token)
    {
        ArgumentNullException.ThrowIfNull(token);

        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseEnvironment(EnvironmentName);

        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "replaced-by-sqlite",
                ["Jwt:Issuer"] = Issuer,
                ["Jwt:Audience"] = Audience,
                ["Jwt:SigningKey"] = SigningKey,
                ["AdminSeed:Email"] = AdminEmail,
                ["AdminSeed:Password"] = AdminPassword,
                ["LoginRateLimit:PermitLimit"] = LoginPermitLimit.ToString(CultureInfo.InvariantCulture),
                ["RegisterRateLimit:PermitLimit"] = RegisterPermitLimit.ToString(CultureInfo.InvariantCulture),
                ["AccountSecurityRateLimit:PermitLimit"] =
                    AccountSecurityPermitLimit.ToString(CultureInfo.InvariantCulture),
                ["AccountEmails:FrontendBaseUrl"] = AccountEmailsFrontendBaseUrl,
                ["Smtp:Host"] = SmtpHost,
                ["Smtp:SenderEmail"] = "noreply@example.test",
                ["FileStorage:RootPath"] = AvatarRoot,
                ["Cors:AllowedOrigins:0"] = AllowedCorsOrigin,
                ["Serilog:WriteTo:1:Args:configure:0:Args:path"] =
                    Path.Combine(Path.GetTempPath(), "taskmanagement-tests", "log-.txt"),
            }));

        builder.ConfigureTestServices(services =>
        {
            SqliteDatabase.ReplaceDbContext(services, _connection);
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            ConfigureTestServices(services);
        });
    }

    protected virtual void ConfigureTestServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
            if (Directory.Exists(AvatarRoot))
            {
                Directory.Delete(AvatarRoot, recursive: true);
            }
        }
    }
}
