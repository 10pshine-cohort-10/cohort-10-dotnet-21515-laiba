using FluentValidation;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Tasks;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Application.Validators;

/// <summary>
/// Validates the shape of a create/update task request. Rules that need the database or the
/// current task (category exists, assignee role, due date not moved into the past) live in TaskService.
/// </summary>
public sealed class SaveTaskRequestValidator : AbstractValidator<SaveTaskRequest>
{
    public SaveTaskRequestValidator()
    {
        RuleFor(r => r.Title)
            .NotEmpty()
            .MaximumLength(TaskConstraints.TitleMaxLength);

        RuleFor(r => r.Description)
            .MaximumLength(TaskConstraints.DescriptionMaxLength);

        RuleFor(r => r.Priority)
            .IsInEnum()
            .WithMessage(ErrorMessages.InvalidPriority);

        RuleFor(r => r.CategoryId)
            .NotEmpty();

        RuleFor(r => r.AssignedToUserId)
            .NotEqual(Guid.Empty)
            .When(r => r.AssignedToUserId.HasValue);
    }
}
