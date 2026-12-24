using FluentAssertions;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Profile;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Constants;

namespace TaskManagement.UnitTests.Application.Validators;

/// <summary>
/// The small validators of the role, password and email operations.
/// </summary>
public class AccountRequestValidatorTests
{
    private const string StrongPassword = "Str0ng!Pass";

    [Theory]
    [InlineData(Roles.Admin, true)]
    [InlineData(Roles.User, true)]
    [InlineData("Owner", false)]
    [InlineData("ADMIN", false)]
    public void ChangeRoleValidator_Role_AcceptsOnlyKnownRoles(string role, bool expected)
    {
        ArgumentNullException.ThrowIfNull(role);

        new ChangeRoleRequestValidator().Validate(new ChangeRoleRequest(role)).IsValid.Should().Be(expected);
    }

    [Fact]
    public void ResetPasswordValidator_ShortPassword_ReturnsNewPasswordError()
    {
        var request = new ResetPasswordRequest(Guid.NewGuid(), "token", "S0rt!");

        new ResetPasswordRequestValidator().Validate(request).Errors
            .Should().ContainSingle(e => e.PropertyName == nameof(ResetPasswordRequest.NewPassword));
    }

    [Fact]
    public void ResetPasswordValidator_MissingUserIdAndToken_ReturnsBothErrors()
    {
        var request = new ResetPasswordRequest(Guid.Empty, string.Empty, StrongPassword);

        new ResetPasswordRequestValidator().Validate(request).Errors.Select(e => e.PropertyName)
            .Should().BeEquivalentTo(nameof(ResetPasswordRequest.UserId), nameof(ResetPasswordRequest.Token));
    }

    [Fact]
    public void ChangePasswordValidator_MissingCurrentPassword_ReturnsCurrentPasswordError()
    {
        var request = new ChangePasswordRequest(string.Empty, StrongPassword);

        new ChangePasswordRequestValidator().Validate(request).Errors
            .Should().ContainSingle(e => e.PropertyName == nameof(ChangePasswordRequest.CurrentPassword));
    }

    [Fact]
    public void ChangePasswordValidator_NewPasswordAboveMaximum_ReturnsNewPasswordError()
    {
        var request = new ChangePasswordRequest(StrongPassword, new string('a', UserConstraints.PasswordMaxLength + 1));

        new ChangePasswordRequestValidator().Validate(request).Errors
            .Should().ContainSingle(e => e.PropertyName == nameof(ChangePasswordRequest.NewPassword));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    public void ChangeEmailValidator_InvalidEmail_ReturnsNewEmailError(string email)
    {
        ArgumentNullException.ThrowIfNull(email);

        new ChangeEmailRequestValidator().Validate(new ChangeEmailRequest(email, StrongPassword)).Errors
            .Should().Contain(e => e.PropertyName == nameof(ChangeEmailRequest.NewEmail))
            .And.OnlyContain(e => e.PropertyName == nameof(ChangeEmailRequest.NewEmail));
    }

    [Fact]
    public void ForgotPasswordValidator_ValidEmail_IsValid()
    {
        new ForgotPasswordRequestValidator().Validate(new ForgotPasswordRequest("jane@example.com"))
            .IsValid.Should().BeTrue();
    }

    [Fact]
    public void ConfirmEmailChangeValidator_MissingToken_ReturnsTokenError()
    {
        var request = new ConfirmEmailChangeRequest(Guid.NewGuid(), "new@example.com", string.Empty);

        new ConfirmEmailChangeRequestValidator().Validate(request).Errors
            .Should().ContainSingle(e => e.PropertyName == nameof(ConfirmEmailChangeRequest.Token));
    }
}
