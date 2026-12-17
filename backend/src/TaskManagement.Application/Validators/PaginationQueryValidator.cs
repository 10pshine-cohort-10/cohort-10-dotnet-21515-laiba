using FluentValidation;
using TaskManagement.Application.DTOs.Common;

namespace TaskManagement.Application.Validators;

/// <summary>
/// Validates page number and page size for list endpoints.
/// </summary>
public sealed class PaginationQueryValidator : AbstractValidator<PaginationQuery>
{
    public PaginationQueryValidator()
    {
        RuleFor(q => q.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(q => q.PageSize)
            .InclusiveBetween(1, PaginationQuery.MaxPageSize);
    }
}
