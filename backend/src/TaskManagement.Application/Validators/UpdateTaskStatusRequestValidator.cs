using FluentValidation;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Tasks;

namespace TaskManagement.Application.Validators;

/// <summary>
/// Validates that a status update contains a known status.
/// </summary>
public sealed class UpdateTaskStatusRequestValidator : AbstractValidator<UpdateTaskStatusRequest>
{
    public UpdateTaskStatusRequestValidator()
    {
        RuleFor(r => r.Status)
            .IsInEnum()
            .WithMessage(ErrorMessages.InvalidStatus);
    }
}
