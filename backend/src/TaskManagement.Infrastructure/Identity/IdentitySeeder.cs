using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Infrastructure.Identity;

/// <summary>
/// Ensures the application roles exist and seeds the Admin account from configuration.
/// Never overwrites or promotes an existing account.
/// </summary>
public sealed class IdentitySeeder
{
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IIdentityService _identityService;
    private readonly AdminSeedOptions _adminOptions;
    private readonly ILogger<IdentitySeeder> _logger;

    public IdentitySeeder(
        RoleManager<IdentityRole<Guid>> roleManager,
        UserManager<ApplicationUser> userManager,
        IIdentityService identityService,
        IOptions<AdminSeedOptions> adminOptions,
        ILogger<IdentitySeeder> logger)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _identityService = identityService;
        _adminOptions = adminOptions.Value;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        await SeedRolesAsync();
        await SeedAdminAsync(cancellationToken);
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in Roles.All)
        {
            if (await _roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await _roleManager.CreateAsync(new IdentityRole<Guid>(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Creating role '{role}' failed: {string.Join(", ", result.Errors.Select(e => e.Code))}.");
            }

            _logger.LogInformation("Role {Role} created", role);
        }
    }

    private async Task SeedAdminAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_adminOptions.Email) || string.IsNullOrWhiteSpace(_adminOptions.Password))
        {
            _logger.LogWarning(
                "Admin account not seeded: {EmailKey} and {PasswordKey} are not configured. Set them with dotnet user-secrets",
                $"{AdminSeedOptions.SectionName}:{nameof(AdminSeedOptions.Email)}",
                $"{AdminSeedOptions.SectionName}:{nameof(AdminSeedOptions.Password)}");
            return;
        }

        var existing = await _userManager.FindByEmailAsync(_adminOptions.Email);
        if (existing is not null)
        {
            if (await _userManager.IsInRoleAsync(existing, Roles.Admin))
            {
                _logger.LogInformation("Admin account {UserId} already exists; no changes made", existing.Id);
            }
            else
            {
                _logger.LogWarning(
                    "Admin account not seeded: the configured email belongs to existing non-admin user {UserId}, which was not promoted",
                    existing.Id);
            }

            return;
        }

        try
        {
            var admin = await _identityService.CreateUserAsync(
                string.IsNullOrWhiteSpace(_adminOptions.Name) ? AdminSeedOptions.DefaultName : _adminOptions.Name.Trim(),
                _adminOptions.Email.Trim(),
                _adminOptions.Password,
                Roles.Admin,
                cancellationToken);

            _logger.LogInformation("Admin account {UserId} seeded", admin.Id);
        }
        catch (ValidationException)
        {
            // IdentityService already logged the rejected error codes (never the password).
            _logger.LogWarning("Admin account not seeded: the configured credentials do not meet the password policy");
        }
        catch (ConflictException)
        {
            _logger.LogWarning("Admin account not seeded: the configured email is already registered");
        }
    }
}
