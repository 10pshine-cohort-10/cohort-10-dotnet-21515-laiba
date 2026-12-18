using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure.Persistence;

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
    private readonly AppDbContext _context;
    private readonly AdminSeedOptions _adminOptions;
    private readonly ILogger<IdentitySeeder> _logger;

    public IdentitySeeder(
        RoleManager<IdentityRole<Guid>> roleManager,
        UserManager<ApplicationUser> userManager,
        IIdentityService identityService,
        AppDbContext context,
        IOptions<AdminSeedOptions> adminOptions,
        ILogger<IdentitySeeder> logger)
    {
        ArgumentNullException.ThrowIfNull(roleManager);
        ArgumentNullException.ThrowIfNull(userManager);
        ArgumentNullException.ThrowIfNull(identityService);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(adminOptions);
        ArgumentNullException.ThrowIfNull(logger);

        _roleManager = roleManager;
        _userManager = userManager;
        _identityService = identityService;
        _context = context;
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

            await CreateRoleAsync(role);
        }
    }

    /// <summary>
    /// Creates a role, accepting that another instance starting at the same time may create it first.
    /// Any failure that leaves the role missing is still thrown.
    /// </summary>
    private async Task CreateRoleAsync(string roleName)
    {
        var role = new IdentityRole<Guid>(roleName);

        try
        {
            var result = await _roleManager.CreateAsync(role);
            if (result.Succeeded)
            {
                _logger.LogInformation("Role {Role} created", roleName);
                return;
            }

            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                throw new InvalidOperationException(
                    $"Creating role '{roleName}' failed: {string.Join(", ", result.Errors.Select(e => e.Code))}.");
            }
        }
        catch (DbUpdateException)
        {
            // The rejected role stays tracked as added; detach it so later saves do not insert it again.
            _context.Entry(role).State = EntityState.Detached;

            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                throw;
            }
        }

        _logger.LogInformation("Role {Role} was already created by another instance", roleName);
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

        // Login rejects longer passwords, so an Admin created with one could never sign in.
        if (_adminOptions.Password.Length > UserConstraints.PasswordMaxLength)
        {
            _logger.LogWarning(
                "Admin account not seeded: {PasswordKey} is longer than the maximum of {MaxLength} characters",
                $"{AdminSeedOptions.SectionName}:{nameof(AdminSeedOptions.Password)}",
                UserConstraints.PasswordMaxLength);
            return;
        }

        var adminName = string.IsNullOrWhiteSpace(_adminOptions.Name)
            ? AdminSeedOptions.DefaultName
            : _adminOptions.Name.Trim();

        if (adminName.Length > UserConstraints.NameMaxLength)
        {
            _logger.LogWarning(
                "Admin account not seeded: {NameKey} is longer than the maximum of {MaxLength} characters",
                $"{AdminSeedOptions.SectionName}:{nameof(AdminSeedOptions.Name)}",
                UserConstraints.NameMaxLength);
            return;
        }

        try
        {
            var admin = await _identityService.CreateUserAsync(
                adminName,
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
