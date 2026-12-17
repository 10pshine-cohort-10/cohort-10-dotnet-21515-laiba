using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure;
using TaskManagement.Infrastructure.Identity;

namespace TaskManagement.UnitTests.Common;

/// <summary>
/// The production Infrastructure registrations (Identity, password policy, services)
/// running on an in-memory SQLite database.
/// </summary>
internal sealed class IdentityTestHost : IAsyncDisposable
{
    public const string SigningKey = "test-signing-key-that-is-at-least-32-bytes-long!";

    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;

    public IdentityTestHost(Action<IServiceCollection>? configureServices = null)
    {
        _connection = SqliteDatabase.CreateOpenConnection();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddInfrastructure();
        services.AddSingleton(Options.Create(new JwtOptions
        {
            Issuer = "test-issuer",
            Audience = "test-audience",
            SigningKey = SigningKey,
        }));
        SqliteDatabase.ReplaceDbContext(services, _connection);
        configureServices?.Invoke(services);

        _provider = services.BuildServiceProvider();
        Scope = _provider.CreateAsyncScope();
    }

    public AsyncServiceScope Scope { get; }

    public T Get<T>()
        where T : notnull => Scope.ServiceProvider.GetRequiredService<T>();

    public async Task SeedRolesAsync()
    {
        var roleManager = Get<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in Roles.All)
        {
            await roleManager.CreateAsync(new IdentityRole<Guid>(role));
        }
    }

    public async ValueTask DisposeAsync()
    {
        await Scope.DisposeAsync();
        await _provider.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
