using FluentValidation;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Application.Validators;

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(r => r.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(UserConstraints.EmailMaxLength);
    }
}
