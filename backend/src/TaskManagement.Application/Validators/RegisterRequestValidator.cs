using FluentValidation;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Application.Validators;

/// <summary>
/// Validates the shape of a registration request. Password strength rules are enforced by the
/// Identity password policy so they are defined in exactly one place.
/// </summary>
public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(r => r.Name)
            .NotEmpty()
            .MaximumLength(UserConstraints.NameMaxLength);

        RuleFor(r => r.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(UserConstraints.EmailMaxLength);

        RuleFor(r => r.Password)
            .NotEmpty()
            .MinimumLength(UserConstraints.PasswordMinLength)
            .MaximumLength(UserConstraints.PasswordMaxLength);
    }
}
