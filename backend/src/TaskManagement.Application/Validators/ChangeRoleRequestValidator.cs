using FluentValidation;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Application.Validators;

public sealed class ChangeRoleRequestValidator : AbstractValidator<ChangeRoleRequest>
{
    public ChangeRoleRequestValidator()
    {
        RuleFor(r => r.Role)
            .Must(role => Roles.All.Contains(role))
            .WithMessage(ErrorMessages.InvalidRole);
    }
}
