using FluentValidation;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Application.Validators;

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(r => r.UserId).NotEmpty();
        RuleFor(r => r.Token).NotEmpty();

        RuleFor(r => r.NewPassword)
            .NotEmpty()
            .MinimumLength(UserConstraints.PasswordMinLength)
            .MaximumLength(UserConstraints.PasswordMaxLength);
    }
}
