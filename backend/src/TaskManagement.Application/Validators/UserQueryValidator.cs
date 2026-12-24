using FluentValidation;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Application.Validators;

/// <summary>
/// Validates user list paging and the role filter.
/// </summary>
public sealed class UserQueryValidator : AbstractValidator<UserQuery>
{
    public UserQueryValidator()
    {
        Include(new PaginationQueryValidator());

        RuleFor(q => q.Role)
            .Must(role => Roles.All.Contains(role))
            .When(q => q.Role is not null)
            .WithMessage(ErrorMessages.InvalidRole);

        RuleFor(q => q.Search)
            .MaximumLength(UserConstraints.SearchMaxLength);
    }
}
