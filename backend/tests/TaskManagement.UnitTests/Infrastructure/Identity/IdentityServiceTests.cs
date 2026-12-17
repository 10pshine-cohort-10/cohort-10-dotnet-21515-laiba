using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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
        stored.PasswordHash.Should().NotBeNullOrEmpty();
        stored.PasswordHash.Should().NotContain(Password);
        _host.Get<IPasswordHasher<ApplicationUser>>()
            .VerifyHashedPassword(stored, stored.PasswordHash!, Password)
            .Should().NotBe(PasswordVerificationResult.Failed);
    }

    [Fact]
    public async Task CreateUserAsync_ValidInput_AssignsRequestedRole()
    {
        var created = await _sut.CreateUserAsync("Jane", "jane@example.com", Password, Roles.User, CancellationToken.None);

        var user = await _host.Get<UserManager<ApplicationUser>>().FindByIdAsync(created.Id.ToString());
        var roles = await _host.Get<UserManager<ApplicationUser>>().GetRolesAsync(user!);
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
    public async Task ValidateCredentialsAsync_CorrectPassword_ReturnsUserWithRole()
    {
        var created = await _sut.CreateUserAsync("Jane", "jane@example.com", Password, Roles.Admin, CancellationToken.None);

        var result = await _sut.ValidateCredentialsAsync("jane@example.com", Password, CancellationToken.None);

        result.Should().BeEquivalentTo(created);
        result!.Role.Should().Be(Roles.Admin);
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

        var result = await _sut.GetUsersAsync(page: 2, pageSize: 2, CancellationToken.None);

        result.TotalCount.Should().Be(3);
        result.TotalPages.Should().Be(2);
        result.Items.Should().ContainSingle().Which.Name.Should().Be("Carol");
    }
}
