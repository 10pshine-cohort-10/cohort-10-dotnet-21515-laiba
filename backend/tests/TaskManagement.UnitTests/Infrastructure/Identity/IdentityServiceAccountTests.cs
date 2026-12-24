using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TaskManagement.Application.Constants;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.UnitTests.Common;

namespace TaskManagement.UnitTests.Infrastructure.Identity;

/// <summary>
/// Role changes, profile updates and the emailed-token flows against the real Identity stores on SQLite.
/// </summary>
public class IdentityServiceAccountTests : IAsyncLifetime
{
    private const string Password = "Str0ng!Pass";
    private const string NewPassword = "N3w!Password";

    private readonly IdentityTestHost _host = new();
    private IIdentityService _sut = null!;

    public async Task InitializeAsync()
    {
        await _host.SeedRolesAsync();
        _sut = _host.Get<IIdentityService>();
    }

    public async Task DisposeAsync() => await _host.DisposeAsync();

    [Fact]
    public async Task ChangeRoleAsync_PromoteUser_MakesThemAdminWithOnlyTheAdminRole()
    {
        await CreateAsync("Admin", Roles.Admin);
        var bob = await CreateAsync("Bob", Roles.User);

        var change = await _sut.ChangeRoleAsync(bob, Roles.Admin, CancellationToken.None);

        change.PreviousRole.Should().Be(Roles.User);
        change.User.Role.Should().Be(Roles.Admin);
        (await _sut.GetUserRolesAsync(bob, CancellationToken.None)).Should().Equal(Roles.Admin);
    }

    [Fact]
    public async Task ChangeRoleAsync_DemoteOneOfTwoAdmins_MakesThemUser()
    {
        await CreateAsync("Admin", Roles.Admin);
        var second = await CreateAsync("Second", Roles.Admin);

        var change = await _sut.ChangeRoleAsync(second, Roles.User, CancellationToken.None);

        change.User.Role.Should().Be(Roles.User);
        (await _sut.GetUserRolesAsync(second, CancellationToken.None)).Should().Equal(Roles.User);
    }

    [Fact]
    public async Task ChangeRoleAsync_DemoteLastAdmin_ThrowsConflictAndKeepsAdminRole()
    {
        var admin = await CreateAsync("Admin", Roles.Admin);
        await CreateAsync("Bob", Roles.User);

        var act = () => _sut.ChangeRoleAsync(admin, Roles.User, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>().WithMessage(ErrorMessages.LastAdmin);
        (await _sut.GetUserRolesAsync(admin, CancellationToken.None)).Should().Equal(Roles.Admin);
    }

    [Fact]
    public async Task ChangeRoleAsync_SecondAdminDemotedThenFirst_RefusesTheLastOne()
    {
        var first = await CreateAsync("First", Roles.Admin);
        var second = await CreateAsync("Second", Roles.Admin);

        await _sut.ChangeRoleAsync(second, Roles.User, CancellationToken.None);
        var act = () => _sut.ChangeRoleAsync(first, Roles.User, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task ChangeRoleAsync_RoleChanges_EndsTheUsersSessionsAndRenewsAdminRoleStamp()
    {
        await CreateAsync("Admin", Roles.Admin);
        var bob = await CreateAsync("Bob", Roles.User);
        var session = (await _sut.ValidateCredentialsAsync("bob@example.com", Password, CancellationToken.None))!;
        var adminStampBefore = await AdminRoleStampAsync();

        await _sut.ChangeRoleAsync(bob, Roles.Admin, CancellationToken.None);

        (await _sut.IsSessionValidAsync(bob, session.SessionStamp, CancellationToken.None)).Should().BeFalse();
        (await AdminRoleStampAsync()).Should().NotBe(adminStampBefore);
    }

    [Fact]
    public async Task ChangeRoleAsync_SameRole_ChangesNothingAndKeepsSessions()
    {
        var bob = await CreateAsync("Bob", Roles.User);
        var session = (await _sut.ValidateCredentialsAsync("bob@example.com", Password, CancellationToken.None))!;

        var change = await _sut.ChangeRoleAsync(bob, Roles.User, CancellationToken.None);

        change.PreviousRole.Should().Be(Roles.User);
        (await _sut.IsSessionValidAsync(bob, session.SessionStamp, CancellationToken.None)).Should().BeTrue();
    }

    [Fact]
    public async Task ChangeRoleAsync_UnknownUser_ThrowsNotFoundException()
    {
        var act = () => _sut.ChangeRoleAsync(Guid.NewGuid(), Roles.Admin, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task IsSessionValidAsync_StampFromAnotherUser_ReturnsFalse()
    {
        await CreateAsync("Bob", Roles.User);
        var carol = await CreateAsync("Carol", Roles.User);
        var bobSession = (await _sut.ValidateCredentialsAsync("bob@example.com", Password, CancellationToken.None))!;

        (await _sut.IsSessionValidAsync(carol, bobSession.SessionStamp, CancellationToken.None)).Should().BeFalse();
    }

    [Fact]
    public async Task GetUsersAsync_Search_MatchesNameOrEmailIgnoringCase()
    {
        await CreateAsync("Alice", Roles.User);
        await CreateAsync("Bob", Roles.User, "robert@example.com");
        await CreateAsync("Carol", Roles.User);

        var byName = await _sut.GetUsersAsync(1, 10, null, "ALI", CancellationToken.None);
        var byEmail = await _sut.GetUsersAsync(1, 10, null, "robert@", CancellationToken.None);

        byName.Items.Select(u => u.Name).Should().Equal("Alice");
        byEmail.Items.Select(u => u.Name).Should().Equal("Bob");
        byEmail.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task CreateUserAsync_NewUser_RecordsCreationTimeInUtc()
    {
        var bob = await CreateAsync("Bob", Roles.User);

        var profile = await _sut.GetProfileAsync(bob, CancellationToken.None);

        profile!.CreatedAtUtc.Should().NotBeNull();
        profile.CreatedAtUtc!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task UpdateProfileAsync_NewValues_SavesThemWithoutEndingSessions()
    {
        var bob = await CreateAsync("Bob", Roles.User);
        var session = (await _sut.ValidateCredentialsAsync("bob@example.com", Password, CancellationToken.None))!;

        var profile = await _sut.UpdateProfileAsync(bob, "Robert", "Builds things.", "+44 20 7946 0958", CancellationToken.None);

        profile.Should().BeEquivalentTo(new
        {
            Name = "Robert",
            Bio = "Builds things.",
            PhoneNumber = "+44 20 7946 0958",
            Role = Roles.User,
            Email = "bob@example.com",
        });
        (await _sut.IsSessionValidAsync(bob, session.SessionStamp, CancellationToken.None)).Should().BeTrue();
    }

    [Fact]
    public async Task SetAvatarAsync_ReplacesAvatar_ReturnsPreviousFileNameAndExposesUrl()
    {
        var bob = await CreateAsync("Bob", Roles.User);
        await _sut.SetAvatarAsync(bob, "0123456789abcdef0123456789abcdef.png", CancellationToken.None);

        var previous = await _sut.SetAvatarAsync(bob, "fedcba9876543210fedcba9876543210.webp", CancellationToken.None);

        previous.Should().Be("0123456789abcdef0123456789abcdef.png");
        (await _sut.GetUserByIdAsync(bob, CancellationToken.None))!.AvatarUrl
            .Should().Be("/api/avatars/fedcba9876543210fedcba9876543210.webp");
    }

    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_ThrowsValidationExceptionOnCurrentPassword()
    {
        var bob = await CreateAsync("Bob", Roles.User);

        var act = () => _sut.ChangePasswordAsync(bob, "Wr0ng!Pass", NewPassword, CancellationToken.None);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e =>
                e.PropertyName == "CurrentPassword" && e.ErrorMessage == ErrorMessages.IncorrectPassword);
    }

    [Fact]
    public async Task ChangePasswordAsync_WeakNewPassword_ThrowsValidationExceptionOnNewPassword()
    {
        var bob = await CreateAsync("Bob", Roles.User);

        var act = () => _sut.ChangePasswordAsync(bob, Password, "alllowercase1", CancellationToken.None);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().OnlyContain(e => e.PropertyName == "NewPassword");
    }

    [Fact]
    public async Task ChangePasswordAsync_Valid_ReturnsNewSessionAndEndsOldOne()
    {
        var bob = await CreateAsync("Bob", Roles.User);
        var oldSession = (await _sut.ValidateCredentialsAsync("bob@example.com", Password, CancellationToken.None))!;

        var newSession = await _sut.ChangePasswordAsync(bob, Password, NewPassword, CancellationToken.None);

        (await _sut.IsSessionValidAsync(bob, oldSession.SessionStamp, CancellationToken.None)).Should().BeFalse();
        (await _sut.IsSessionValidAsync(bob, newSession.SessionStamp, CancellationToken.None)).Should().BeTrue();
        (await _sut.CheckPasswordAsync(bob, NewPassword, CancellationToken.None)).Should().BeTrue();
    }

    [Fact]
    public async Task CreatePasswordResetTokenAsync_UnknownEmail_ReturnsNull()
    {
        var token = await _sut.CreatePasswordResetTokenAsync("nobody@example.com", CancellationToken.None);

        token.Should().BeNull();
    }

    [Fact]
    public async Task ResetPasswordAsync_ValidToken_SetsPasswordAndTheTokenCannotBeUsedAgain()
    {
        var bob = await CreateAsync("Bob", Roles.User);
        var token = (await _sut.CreatePasswordResetTokenAsync("BOB@example.com", CancellationToken.None))!;

        var first = await _sut.ResetPasswordAsync(bob, token.Token, NewPassword, CancellationToken.None);
        var second = await _sut.ResetPasswordAsync(bob, token.Token, "An0ther!Pass", CancellationToken.None);

        first.Should().BeTrue();
        second.Should().BeFalse();
        token.Email.Should().Be("bob@example.com");
        (await _sut.CheckPasswordAsync(bob, NewPassword, CancellationToken.None)).Should().BeTrue();
    }

    [Fact]
    public async Task ResetPasswordAsync_ValidToken_EndsEverySession()
    {
        var bob = await CreateAsync("Bob", Roles.User);
        var session = (await _sut.ValidateCredentialsAsync("bob@example.com", Password, CancellationToken.None))!;
        var token = (await _sut.CreatePasswordResetTokenAsync("bob@example.com", CancellationToken.None))!;

        await _sut.ResetPasswordAsync(bob, token.Token, NewPassword, CancellationToken.None);

        (await _sut.IsSessionValidAsync(bob, session.SessionStamp, CancellationToken.None)).Should().BeFalse();
    }

    [Theory]
    [InlineData("not-a-token")]
    [InlineData("")]
    public async Task ResetPasswordAsync_InvalidToken_ReturnsFalseAndKeepsPassword(string token)
    {
        ArgumentNullException.ThrowIfNull(token);
        var bob = await CreateAsync("Bob", Roles.User);

        var result = await _sut.ResetPasswordAsync(bob, token, NewPassword, CancellationToken.None);

        result.Should().BeFalse();
        (await _sut.CheckPasswordAsync(bob, Password, CancellationToken.None)).Should().BeTrue();
    }

    [Fact]
    public async Task ResetPasswordAsync_TokenOfAnotherUser_ReturnsFalse()
    {
        await CreateAsync("Bob", Roles.User);
        var carol = await CreateAsync("Carol", Roles.User);
        var bobToken = (await _sut.CreatePasswordResetTokenAsync("bob@example.com", CancellationToken.None))!;

        var result = await _sut.ResetPasswordAsync(carol, bobToken.Token, NewPassword, CancellationToken.None);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task ResetPasswordAsync_ExpiredToken_ReturnsFalse()
    {
        await using var host = new IdentityTestHost(services =>
            services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.Zero));
        await host.SeedRolesAsync();
        var sut = host.Get<IIdentityService>();
        var bob = await sut.CreateUserAsync("Bob", "bob@example.com", Password, Roles.User, CancellationToken.None);
        var token = (await sut.CreatePasswordResetTokenAsync("bob@example.com", CancellationToken.None))!;
        await Task.Delay(20);

        var result = await sut.ResetPasswordAsync(bob.Id, token.Token, NewPassword, CancellationToken.None);

        result.Should().BeFalse();
    }

    [Fact]
    public void TokenLifespan_FromAccountEmailOptions_DefaultsToThirtyMinutes()
    {
        var lifespan = _host.Get<IOptions<DataProtectionTokenProviderOptions>>().Value.TokenLifespan;

        lifespan.Should().Be(TimeSpan.FromMinutes(30));
    }

    [Fact]
    public async Task ConfirmEmailChangeAsync_ValidToken_ChangesEmailAndUserNameAndEndsSessions()
    {
        var bob = await CreateAsync("Bob", Roles.User);
        var session = (await _sut.ValidateCredentialsAsync("bob@example.com", Password, CancellationToken.None))!;
        var token = await _sut.CreateEmailChangeTokenAsync(bob, "robert@example.com", CancellationToken.None);

        var result = await _sut.ConfirmEmailChangeAsync(bob, "robert@example.com", token.Token, CancellationToken.None);

        result.Should().BeTrue();
        token.Email.Should().Be("robert@example.com");
        (await _sut.ValidateCredentialsAsync("robert@example.com", Password, CancellationToken.None)).Should().NotBeNull();
        (await _sut.ValidateCredentialsAsync("bob@example.com", Password, CancellationToken.None)).Should().BeNull();
        (await _sut.IsSessionValidAsync(bob, session.SessionStamp, CancellationToken.None)).Should().BeFalse();
    }

    [Fact]
    public async Task ConfirmEmailChangeAsync_TokenForAnotherEmail_ReturnsFalseAndKeepsEmail()
    {
        var bob = await CreateAsync("Bob", Roles.User);
        var token = await _sut.CreateEmailChangeTokenAsync(bob, "robert@example.com", CancellationToken.None);

        var result = await _sut.ConfirmEmailChangeAsync(bob, "attacker@example.com", token.Token, CancellationToken.None);

        result.Should().BeFalse();
        (await _sut.GetUserByIdAsync(bob, CancellationToken.None))!.Email.Should().Be("bob@example.com");
    }

    [Fact]
    public async Task ConfirmEmailChangeAsync_EmailTakenSinceRequest_ThrowsConflictException()
    {
        var bob = await CreateAsync("Bob", Roles.User);
        var token = await _sut.CreateEmailChangeTokenAsync(bob, "carol@example.com", CancellationToken.None);
        await CreateAsync("Carol", Roles.User);

        var act = () => _sut.ConfirmEmailChangeAsync(bob, "carol@example.com", token.Token, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    private async Task<Guid> CreateAsync(string name, string role, string? email = null)
    {
        var user = await _sut.CreateUserAsync(
            name,
            email ?? $"{name.ToLowerInvariant()}@example.com",
            Password,
            role,
            CancellationToken.None);
        return user.Id;
    }

    private async Task<string?> AdminRoleStampAsync() =>
        await _host.Get<AppDbContext>().Roles.AsNoTracking()
            .Where(r => r.Name == Roles.Admin)
            .Select(r => r.ConcurrencyStamp)
            .SingleAsync();
}
