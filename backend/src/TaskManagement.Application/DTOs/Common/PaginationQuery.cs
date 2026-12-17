namespace TaskManagement.Application.DTOs.Common;

/// <summary>
/// Page number and page size for list endpoints.
/// </summary>
public record PaginationQuery
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int Page { get; init; } = DefaultPage;

    public int PageSize { get; init; } = DefaultPageSize;
}
