using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.UnitTests.Common;

namespace TaskManagement.UnitTests.Infrastructure.Identity;

public class IdentitySeederTests : IAsyncLifetime
{
    private const string AdminEmail = "admin@example.com";
    private const string AdminPassword = "Adm1n!Pass";

    private readonly IdentityTestHost _host = new();
    private readonly Mock<ILogger<IdentitySeeder>> _logger = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _host.DisposeAsync();

    [Fact]
    public async Task SeedAsync_AdminCredentialsMissing_CreatesRolesSkipsAdminAndLogsWarning()
    {
        await CreateSeeder(new AdminSeedOptions()).SeedAsync(CancellationToken.None);

        var roleManager = _host.Get<RoleManager<IdentityRole<Guid>>>();
        (await roleManager.RoleExistsAsync(Roles.Admin)).Should().BeTrue();
        (await roleManager.RoleExistsAsync(Roles.User)).Should().BeTrue();
        (await UserManager.GetUsersInRoleAsync(Roles.Admin)).Should().BeEmpty();
        VerifyWarningLogged();
    }

    [Fact]
    public async Task SeedAsync_AdminCredentialsConfigured_CreatesAdminInAdminRole()
    {
        await CreateSeeder(AdminOptions(AdminPassword)).SeedAsync(CancellationToken.None);

        var admin = await UserManager.FindByEmailAsync(AdminEmail);
        admin.Should().NotBeNull();
        (await UserManager.IsInRoleAsync(admin!, Roles.Admin)).Should().BeTrue();
        (await UserManager.CheckPasswordAsync(admin!, AdminPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task SeedAsync_AdminAlreadyExists_DoesNotOverwritePassword()
    {
        await CreateSeeder(AdminOptions(AdminPassword)).SeedAsync(CancellationToken.None);
        var originalHash = (await UserManager.FindByEmailAsync(AdminEmail))!.PasswordHash;

        await CreateSeeder(AdminOptions("Different!Pass9")).SeedAsync(CancellationToken.None);

        var admin = await UserManager.FindByEmailAsync(AdminEmail);
        admin!.PasswordHash.Should().Be(originalHash);
        (await UserManager.CheckPasswordAsync(admin, AdminPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task SeedAsync_EmailBelongsToExistingNormalUser_DoesNotPromoteToAdmin()
    {
        await _host.SeedRolesAsync();
        await _host.Get<IIdentityService>()
            .CreateUserAsync("Squatter", AdminEmail, "Squ4tter!Pass", Roles.User, CancellationToken.None);

        await CreateSeeder(AdminOptions(AdminPassword)).SeedAsync(CancellationToken.None);

        var user = await UserManager.FindByEmailAsync(AdminEmail);
        (await UserManager.IsInRoleAsync(user!, Roles.Admin)).Should().BeFalse();
        (await UserManager.CheckPasswordAsync(user!, AdminPassword)).Should().BeFalse();
        VerifyWarningLogged();
    }

    [Fact]
    public async Task SeedAsync_AdminPasswordViolatesPolicy_DoesNotThrowAndCreatesNoAdmin()
    {
        var act = () => CreateSeeder(AdminOptions("weak")).SeedAsync(CancellationToken.None);

        await act.Should().NotThrowAsync();
        (await UserManager.FindByEmailAsync(AdminEmail)).Should().BeNull();
        VerifyWarningLogged();
    }

    private UserManager<ApplicationUser> UserManager => _host.Get<UserManager<ApplicationUser>>();

    private static AdminSeedOptions AdminOptions(string password) => new()
    {
        Email = AdminEmail,
        Password = password,
        Name = "Admin",
    };

    private IdentitySeeder CreateSeeder(AdminSeedOptions options) => new(
        _host.Get<RoleManager<IdentityRole<Guid>>>(),
        UserManager,
        _host.Get<IIdentityService>(),
        Options.Create(options),
        _logger.Object);

    private void VerifyWarningLogged() =>
        _logger.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
}
