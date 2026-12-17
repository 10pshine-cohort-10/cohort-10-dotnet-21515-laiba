using FluentValidation;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Application.Validators;

/// <summary>
/// Validates that a login request contains both credentials.
/// </summary>
public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(r => r.Email)
            .NotEmpty()
            .MaximumLength(UserConstraints.EmailMaxLength);

        RuleFor(r => r.Password)
            .NotEmpty()
            .MaximumLength(UserConstraints.PasswordMaxLength);
    }
}
