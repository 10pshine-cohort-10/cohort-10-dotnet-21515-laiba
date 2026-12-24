using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.UnitTests.Common;

namespace TaskManagement.UnitTests.Infrastructure.Identity;

public class IdentityServiceTests : IAsyncLifetime
{
    private const string Password = "Str0ng!Pass";

    private readonly IdentityTestHost _host = new();
    private IIdentityService _sut = null!;

    public async Task InitializeAsync()
    {
        await _host.SeedRolesAsync();
        _sut = _host.Get<IIdentityService>();
    }

    public async Task DisposeAsync() => await _host.DisposeAsync();

    [Fact]
    public async Task CreateUserAsync_ValidInput_StoresHashedPasswordNeverPlainText()
    {
        var created = await _sut.CreateUserAsync("Jane", "jane@example.com", Password, Roles.User, CancellationToken.None);

        var stored = await _host.Get<AppDbContext>().Users.AsNoTracking().SingleAsync(u => u.Id == created.Id);
        var passwordHash = stored.PasswordHash.Should().NotBeNullOrEmpty().And.Subject;
        passwordHash.Should().NotContain(Password);
        _host.Get<IPasswordHasher<ApplicationUser>>()
            .VerifyHashedPassword(stored, passwordHash, Password)
            .Should().NotBe(PasswordVerificationResult.Failed);
    }

    [Fact]
    public async Task CreateUserAsync_ValidInput_AssignsRequestedRole()
    {
        var created = await _sut.CreateUserAsync("Jane", "jane@example.com", Password, Roles.User, CancellationToken.None);

        var userManager = _host.Get<UserManager<ApplicationUser>>();
        var user = (await userManager.FindByIdAsync(created.Id.ToString())).Should().BeOfType<ApplicationUser>().Subject;
        var roles = await userManager.GetRolesAsync(user);
        roles.Should().Equal(Roles.User);
    }

    [Fact]
    public async Task CreateUserAsync_PasswordViolatesPolicy_ThrowsValidationExceptionAndCreatesNoUser()
    {
        var act = () => _sut.CreateUserAsync("Jane", "jane@example.com", "alllowercase1!", Roles.User, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        (await _host.Get<AppDbContext>().Users.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task CreateUserAsync_EmailDiffersOnlyByCase_ThrowsConflictException()
    {
        await _sut.CreateUserAsync("Jane", "jane@example.com", Password, Roles.User, CancellationToken.None);

        var act = () => _sut.CreateUserAsync("Other", "JANE@example.com", Password, Roles.User, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task ValidateCredentialsAsync_CorrectPassword_ReturnsUserWithRoleAndSessionStamp()
    {
        var created = await _sut.CreateUserAsync("Jane", "jane@example.com", Password, Roles.Admin, CancellationToken.None);

        var result = await _sut.ValidateCredentialsAsync("jane@example.com", Password, CancellationToken.None);

        var authenticated = result.Should().BeOfType<AuthenticatedUser>().Subject;
        authenticated.User.Should().BeEquivalentTo(created);
        authenticated.User.Role.Should().Be(Roles.Admin);
        authenticated.SessionStamp.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ValidateCredentialsAsync_WrongPassword_ReturnsNull()
    {
        await _sut.CreateUserAsync("Jane", "jane@example.com", Password, Roles.User, CancellationToken.None);

        var result = await _sut.ValidateCredentialsAsync("jane@example.com", "Wr0ng!Pass", CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task ValidateCredentialsAsync_UnknownEmail_ReturnsNull()
    {
        var result = await _sut.ValidateCredentialsAsync("nobody@example.com", Password, CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task ValidateCredentialsAsync_UnknownEmail_StillVerifiesThePasswordOnce()
    {
        var hasher = new Mock<IPasswordHasher<ApplicationUser>>();
        await using var host = new IdentityTestHost(services => services.AddSingleton(hasher.Object));

        await host.Get<IIdentityService>()
            .ValidateCredentialsAsync("nobody@example.com", Password, CancellationToken.None);

        hasher.Verify(
            h => h.VerifyHashedPassword(It.IsAny<ApplicationUser>(), It.IsAny<string>(), Password),
            Times.Once);
    }

    [Fact]
    public async Task EmailExistsAsync_DifferentCase_ReturnsTrue()
    {
        await _sut.CreateUserAsync("Jane", "jane@example.com", Password, Roles.User, CancellationToken.None);

        var exists = await _sut.EmailExistsAsync("Jane@Example.com", CancellationToken.None);

        exists.Should().BeTrue();
    }

    [Fact]
    public async Task GetUserRolesAsync_ExistingUser_ReturnsRoleNames()
    {
        var admin = await _sut.CreateUserAsync("Admin", "admin@example.com", Password, Roles.Admin, CancellationToken.None);

        var roles = await _sut.GetUserRolesAsync(admin.Id, CancellationToken.None);

        roles.Should().Equal(Roles.Admin);
    }

    [Fact]
    public async Task GetUserRolesAsync_UnknownUser_ReturnsNull()
    {
        var roles = await _sut.GetUserRolesAsync(Guid.NewGuid(), CancellationToken.None);

        roles.Should().BeNull();
    }

    [Fact]
    public async Task GetUsersAsync_SecondPage_ReturnsUsersOrderedByNameWithTotalCount()
    {
        foreach (var name in new[] { "Carol", "Alice", "Bob" })
        {
            await _sut.CreateUserAsync(name, $"{name.ToLowerInvariant()}@example.com", Password, Roles.User, CancellationToken.None);
        }

        var result = await _sut.GetUsersAsync(page: 2, pageSize: 2, role: null, search: null, CancellationToken.None);

        result.TotalCount.Should().Be(3);
        result.TotalPages.Should().Be(2);
        result.Items.Should().ContainSingle().Which.Name.Should().Be("Carol");
    }

    [Fact]
    public async Task GetUsersAsync_NoRoleFilter_ReturnsEveryUserWithTheirRole()
    {
        await _sut.CreateUserAsync("Admin", "admin@example.com", Password, Roles.Admin, CancellationToken.None);
        await _sut.CreateUserAsync("Bob", "bob@example.com", Password, Roles.User, CancellationToken.None);

        var result = await _sut.GetUsersAsync(page: 1, pageSize: 10, role: null, search: null, CancellationToken.None);

        result.Items.Select(u => (u.Name, u.Role)).Should().Equal(("Admin", Roles.Admin), ("Bob", Roles.User));
    }

    [Fact]
    public async Task GetUsersAsync_UserRoleFilter_ExcludesAdminsFromItemsAndTotal()
    {
        await _sut.CreateUserAsync("Admin", "admin@example.com", Password, Roles.Admin, CancellationToken.None);
        await _sut.CreateUserAsync("Bob", "bob@example.com", Password, Roles.User, CancellationToken.None);
        await _sut.CreateUserAsync("Carol", "carol@example.com", Password, Roles.User, CancellationToken.None);

        var result = await _sut.GetUsersAsync(page: 1, pageSize: 10, Roles.User, search: null, CancellationToken.None);

        result.TotalCount.Should().Be(2);
        result.Items.Select(u => u.Name).Should().Equal("Bob", "Carol");
        result.Items.Should().OnlyContain(u => u.Role == Roles.User);
    }

    [Fact]
    public async Task GetUsersAsync_AdminRoleFilter_ReturnsOnlyAdmins()
    {
        await _sut.CreateUserAsync("Admin", "admin@example.com", Password, Roles.Admin, CancellationToken.None);
        await _sut.CreateUserAsync("Bob", "bob@example.com", Password, Roles.User, CancellationToken.None);

        var result = await _sut.GetUsersAsync(page: 1, pageSize: 10, Roles.Admin, search: null, CancellationToken.None);

        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle().Which.Name.Should().Be("Admin");
    }
}
