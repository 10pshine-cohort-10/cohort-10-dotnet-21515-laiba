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
            .InclusiveBetween(1, PaginationQuery.MaxPage);

        RuleFor(q => q.PageSize)
            .InclusiveBetween(1, PaginationQuery.MaxPageSize);
    }
}
