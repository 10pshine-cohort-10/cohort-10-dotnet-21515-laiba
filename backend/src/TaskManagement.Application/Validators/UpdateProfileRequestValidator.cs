using System.Text.RegularExpressions;
using FluentValidation;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Profile;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Application.Validators;

public sealed partial class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(r => r.Name)
            .NotEmpty()
            .MaximumLength(UserConstraints.NameMaxLength);

        RuleFor(r => r.Bio)
            .MaximumLength(UserConstraints.BioMaxLength);

        // Checked trimmed, because the service trims it before saving.
        RuleFor(r => r.PhoneNumber)
            .Must(phone => phone!.Trim().Length <= UserConstraints.PhoneNumberMaxLength
                && PhoneNumberPattern().IsMatch(phone.Trim()))
            .WithMessage(ErrorMessages.InvalidPhoneNumber)
            .When(r => !string.IsNullOrWhiteSpace(r.PhoneNumber));
    }

    // An optional +, then 7-32 digits, spaces, dashes, dots or brackets, starting with a digit or bracket.
    [GeneratedRegex(@"^\+?[0-9(][0-9 ()\-.]{6,30}$", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneNumberPattern();
}
