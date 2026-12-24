using FluentValidation;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Application.Validators;

public sealed class ConfirmEmailChangeRequestValidator : AbstractValidator<ConfirmEmailChangeRequest>
{
    public ConfirmEmailChangeRequestValidator()
    {
        RuleFor(r => r.UserId).NotEmpty();
        RuleFor(r => r.NewEmail)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(UserConstraints.EmailMaxLength);

        RuleFor(r => r.Token).NotEmpty();
    }
}
