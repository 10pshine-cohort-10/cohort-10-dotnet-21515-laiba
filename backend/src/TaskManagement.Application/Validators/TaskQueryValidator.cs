using FluentValidation;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Tasks;

namespace TaskManagement.Application.Validators;

/// <summary>
/// Validates task list paging and filters.
/// </summary>
public sealed class TaskQueryValidator : AbstractValidator<TaskQuery>
{
    public TaskQueryValidator()
    {
        Include(new PaginationQueryValidator());

        RuleFor(q => q.Status)
            .IsInEnum()
            .When(q => q.Status.HasValue)
            .WithMessage(ErrorMessages.InvalidStatus);

        RuleFor(q => q.Priority)
            .IsInEnum()
            .When(q => q.Priority.HasValue)
            .WithMessage(ErrorMessages.InvalidPriority);

        RuleFor(q => q.CategoryId)
            .NotEqual(Guid.Empty)
            .When(q => q.CategoryId.HasValue);
    }
}
