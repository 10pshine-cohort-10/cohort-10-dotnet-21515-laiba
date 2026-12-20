using TaskManagement.Application.DTOs.Common;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.DTOs.Tasks;

/// <summary>
/// Paging plus optional filters for the task list.
/// </summary>
public sealed record TaskQuery : PaginationQuery
{
    public TaskItemStatus? Status { get; init; }

    public TaskPriority? Priority { get; init; }

    public Guid? CategoryId { get; init; }

    /// <summary>
    /// Text the task title must contain, ignoring case. Blank means no title filter.
    /// </summary>
    public string? Search { get; init; }
}
