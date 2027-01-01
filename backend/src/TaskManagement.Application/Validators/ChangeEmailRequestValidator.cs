using FluentValidation;
using TaskManagement.Application.DTOs.Profile;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Application.Validators;

public sealed class ChangeEmailRequestValidator : AbstractValidator<ChangeEmailRequest>
{
    public ChangeEmailRequestValidator()
    {
        RuleFor(r => r.NewEmail)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(UserConstraints.EmailMaxLength);

        RuleFor(r => r.CurrentPassword).NotEmpty();
    }
}
