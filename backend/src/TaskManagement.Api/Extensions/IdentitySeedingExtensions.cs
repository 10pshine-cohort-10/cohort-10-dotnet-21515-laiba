using TaskManagement.Infrastructure.Identity;

namespace TaskManagement.Api.Extensions;

/// <summary>
/// Wires up role and Admin account seeding.
/// </summary>
public static class IdentitySeedingExtensions
{
    /// <summary>
    /// Binds the optional Admin seed credentials (expected in user-secrets).
    /// </summary>
    public static IServiceCollection AddAdminSeedOptions(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<AdminSeedOptions>()
            .BindConfiguration(AdminSeedOptions.SectionName);

        return services;
    }

    /// <summary>
    /// Ensures the roles exist and seeds the Admin account if its credentials are configured.
    /// </summary>
    public static async Task SeedIdentityAsync(this WebApplication app, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);

        await using var scope = app.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
        await seeder.SeedAsync(cancellationToken);
    }
}
