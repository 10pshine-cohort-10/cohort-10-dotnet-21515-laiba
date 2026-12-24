using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Tasks;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Persistence.Repositories;

public sealed class TaskRepository : ITaskRepository
{
    private readonly AppDbContext _context;

    public TaskRepository(AppDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
    }

    public void Add(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);

        _context.Tasks.Add(task);
    }

    public void Remove(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);

        _context.Tasks.Remove(task);
    }

    public Task<TaskItem?> GetForUpdateAsync(
        Guid taskId,
        Guid? assignedToUserId,
        CancellationToken cancellationToken) =>
        Scoped(_context.Tasks, assignedToUserId)
            .SingleOrDefaultAsync(t => t.Id == taskId, cancellationToken);

    public Task<TaskDto?> GetByIdAsync(Guid taskId, Guid? assignedToUserId, CancellationToken cancellationToken) =>
        ToDtos(Scoped(_context.Tasks.AsNoTracking(), assignedToUserId).Where(t => t.Id == taskId))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<TaskDto>> GetPagedAsync(
        TaskQuery query,
        Guid? assignedToUserId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tasks = Scoped(_context.Tasks.AsNoTracking(), assignedToUserId);

        if (query.Status.HasValue)
        {
            tasks = tasks.Where(t => t.Status == query.Status.Value);
        }

        if (query.Priority.HasValue)
        {
            tasks = tasks.Where(t => t.Priority == query.Priority.Value);
        }

        if (query.CategoryId.HasValue)
        {
            tasks = tasks.Where(t => t.CategoryId == query.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // Lower-cased on both sides so the match ignores case on every provider, whatever the column collation.
            var search = query.Search.Trim().ToLowerInvariant();
            tasks = tasks.Where(t => t.Title.ToLower().Contains(search));
        }

        var totalCount = await tasks.CountAsync(cancellationToken);

        // Due date ascending with undated tasks last, then newest first; Id keeps paging stable.
        var page = tasks
            .OrderBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenByDescending(t => t.CreatedAtUtc)
            .ThenBy(t => t.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize);

        var items = await ToDtos(page).ToListAsync(cancellationToken);

        return new PagedResult<TaskDto>(items, query.Page, query.PageSize, totalCount);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // The task was deleted, or its assignee (a concurrency token) changed, after it was read.
            throw new ConflictException(ErrorMessages.TaskChangedConcurrently, exception);
        }
    }

    /// <summary>
    /// Restricts a query to the tasks assigned to <paramref name="assignedToUserId"/> when it is set.
    /// This is the single place where a normal user's visibility is enforced.
    /// </summary>
    private static IQueryable<TaskItem> Scoped(IQueryable<TaskItem> tasks, Guid? assignedToUserId) =>
        assignedToUserId.HasValue
            ? tasks.Where(t => t.AssignedToUserId == assignedToUserId.Value)
            : tasks;

    private IQueryable<TaskDto> ToDtos(IQueryable<TaskItem> tasks) =>
        tasks.Select(t => new TaskDto(
            t.Id,
            t.Title,
            t.Description,
            t.Status,
            t.Priority,
            t.DueDate,
            t.CategoryId,
            _context.Categories.Where(c => c.Id == t.CategoryId).Select(c => c.Name).First(),
            t.AssignedToUserId,
            _context.Users.Where(u => u.Id == t.AssignedToUserId).Select(u => u.Name).FirstOrDefault(),
            t.CreatedByUserId,
            t.CreatedAtUtc,
            t.UpdatedAtUtc));
}
