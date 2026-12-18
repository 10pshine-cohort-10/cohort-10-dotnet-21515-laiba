using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.Infrastructure.Persistence;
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

        var admin = await GetAdminAccountAsync();
        (await UserManager.IsInRoleAsync(admin, Roles.Admin)).Should().BeTrue();
        (await UserManager.CheckPasswordAsync(admin, AdminPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task SeedAsync_AdminAlreadyExists_DoesNotOverwritePassword()
    {
        await CreateSeeder(AdminOptions(AdminPassword)).SeedAsync(CancellationToken.None);
        var originalHash = (await GetAdminAccountAsync()).PasswordHash;

        await CreateSeeder(AdminOptions("Different!Pass9")).SeedAsync(CancellationToken.None);

        var admin = await GetAdminAccountAsync();
        admin.PasswordHash.Should().Be(originalHash);
        (await UserManager.CheckPasswordAsync(admin, AdminPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task SeedAsync_EmailBelongsToExistingNormalUser_DoesNotPromoteToAdmin()
    {
        await _host.SeedRolesAsync();
        await _host.Get<IIdentityService>()
            .CreateUserAsync("Squatter", AdminEmail, "Squ4tter!Pass", Roles.User, CancellationToken.None);

        await CreateSeeder(AdminOptions(AdminPassword)).SeedAsync(CancellationToken.None);

        var user = await GetAdminAccountAsync();
        (await UserManager.IsInRoleAsync(user, Roles.Admin)).Should().BeFalse();
        (await UserManager.CheckPasswordAsync(user, AdminPassword)).Should().BeFalse();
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

    [Fact]
    public async Task SeedAsync_AdminPasswordAtMaximumLength_CreatesAdminWhoCanLogIn()
    {
        var password = PasswordOfLength(UserConstraints.PasswordMaxLength);

        await CreateSeeder(AdminOptions(password)).SeedAsync(CancellationToken.None);

        new LoginRequestValidator().Validate(new LoginRequest(AdminEmail, password)).IsValid.Should().BeTrue();
        var admin = await _host.Get<IIdentityService>()
            .ValidateCredentialsAsync(AdminEmail, password, CancellationToken.None);
        admin.Should().BeOfType<UserDto>().Which.Role.Should().Be(Roles.Admin);
    }

    [Fact]
    public async Task SeedAsync_AdminPasswordAboveMaximumLength_CreatesNoAdminAndLogsWarning()
    {
        var password = PasswordOfLength(UserConstraints.PasswordMaxLength + 1);

        await CreateSeeder(AdminOptions(password)).SeedAsync(CancellationToken.None);

        (await UserManager.FindByEmailAsync(AdminEmail)).Should().BeNull();
        VerifyWarningLogged();
    }

    [Fact]
    public async Task SeedAsync_AdminNameAboveMaximumLength_CreatesNoAdminAndLogsWarning()
    {
        var options = new AdminSeedOptions
        {
            Email = AdminEmail,
            Password = AdminPassword,
            Name = new string('A', UserConstraints.NameMaxLength + 1),
        };

        await CreateSeeder(options).SeedAsync(CancellationToken.None);

        (await UserManager.FindByEmailAsync(AdminEmail)).Should().BeNull();
        VerifyWarningLogged();
    }

    /// <summary>
    /// The other instance creates each role either before Identity's duplicate check (which then reports
    /// DuplicateRoleName) or after it (so the insert violates the unique index).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SeedAsync_AnotherInstanceCreatesRolesFirst_SucceedsWithoutDuplicates(bool beforeDuplicateCheck)
    {
        await using var host = new IdentityTestHost(services =>
        {
            var competitor = ServiceDescriptor.Scoped<IRoleValidator<IdentityRole<Guid>>, CompetingInstance>();
            services.Insert(beforeDuplicateCheck ? 0 : services.Count, competitor);
        });

        await CreateSeeder(AdminOptions(AdminPassword), host).SeedAsync(CancellationToken.None);

        var roles = await host.Get<AppDbContext>().Roles.AsNoTracking().Select(r => r.Name).ToListAsync();
        roles.Should().BeEquivalentTo(Roles.All);
        (await host.Get<UserManager<ApplicationUser>>().GetUsersInRoleAsync(Roles.Admin)).Should().ContainSingle();
    }

    [Fact]
    public async Task SeedAsync_DatabaseRejectsRoleAndRoleIsMissing_PropagatesDatabaseError()
    {
        await _host.Get<AppDbContext>().Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER RejectRoles BEFORE INSERT ON AspNetRoles BEGIN SELECT RAISE(ABORT, 'disk failure'); END;");

        var act = () => CreateSeeder(AdminOptions(AdminPassword)).SeedAsync(CancellationToken.None);

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task SeedAsync_IdentityRejectsRoleAndRoleIsMissing_ThrowsInvalidOperationException()
    {
        await using var host = new IdentityTestHost(services =>
            services.AddScoped<IRoleValidator<IdentityRole<Guid>>, RejectingRoleValidator>());

        var act = () => CreateSeeder(AdminOptions(AdminPassword), host).SeedAsync(CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    private UserManager<ApplicationUser> UserManager => _host.Get<UserManager<ApplicationUser>>();

    private async Task<ApplicationUser> GetAdminAccountAsync() =>
        (await UserManager.FindByEmailAsync(AdminEmail)).Should().BeOfType<ApplicationUser>().Subject;

    private static string PasswordOfLength(int length) => "Aa1!".PadRight(length, 'x');

    private static AdminSeedOptions AdminOptions(string password) => new()
    {
        Email = AdminEmail,
        Password = password,
        Name = "Admin",
    };

    private IdentitySeeder CreateSeeder(AdminSeedOptions options) => CreateSeeder(options, _host);

    private IdentitySeeder CreateSeeder(AdminSeedOptions options, IdentityTestHost host) => new(
        host.Get<RoleManager<IdentityRole<Guid>>>(),
        host.Get<UserManager<ApplicationUser>>(),
        host.Get<IIdentityService>(),
        host.Get<AppDbContext>(),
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

    /// <summary>
    /// Plays another app instance: while the seeder is creating a role, it saves the same role first.
    /// </summary>
    private sealed class CompetingInstance : IRoleValidator<IdentityRole<Guid>>
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public CompetingInstance(IServiceScopeFactory scopeFactory)
        {
            ArgumentNullException.ThrowIfNull(scopeFactory);

            _scopeFactory = scopeFactory;
        }

        public async Task<IdentityResult> ValidateAsync(RoleManager<IdentityRole<Guid>> manager, IdentityRole<Guid> role)
        {
            ArgumentNullException.ThrowIfNull(manager);
            ArgumentNullException.ThrowIfNull(role);

            await using var scope = _scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            context.Roles.Add(new IdentityRole<Guid>
            {
                Id = Guid.NewGuid(),
                Name = role.Name,
                NormalizedName = manager.NormalizeKey(role.Name),
            });
            await context.SaveChangesAsync();

            return IdentityResult.Success;
        }
    }

    private sealed class RejectingRoleValidator : IRoleValidator<IdentityRole<Guid>>
    {
        public Task<IdentityResult> ValidateAsync(RoleManager<IdentityRole<Guid>> manager, IdentityRole<Guid> role)
        {
            ArgumentNullException.ThrowIfNull(manager);
            ArgumentNullException.ThrowIfNull(role);

            return Task.FromResult(IdentityResult.Failed(new IdentityError { Code = "Rejected" }));
        }
    }
}
