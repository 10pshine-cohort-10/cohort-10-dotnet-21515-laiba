namespace TaskManagement.Application.DTOs.Common;

/// <summary>
/// Page number and page size for list endpoints.
/// </summary>
public record PaginationQuery
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    // Keeps the row offset, (Page - 1) * PageSize, within int range for every allowed page size.
    public const int MaxPage = int.MaxValue / MaxPageSize;

    public int Page { get; init; } = DefaultPage;

    public int PageSize { get; init; } = DefaultPageSize;
}
