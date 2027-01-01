using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.DTOs.Categories;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Infrastructure.Persistence.Repositories;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _context;

    public CategoryRepository(AppDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
    }

    public Task<bool> ExistsAsync(Guid categoryId, CancellationToken cancellationToken) =>
        _context.Categories
            .AsNoTracking()
            .AnyAsync(c => c.Id == categoryId, cancellationToken);

    // Categories are a small, fixed set of seeded reference data, so the list is not paginated.
    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken) =>
        await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name))
            .ToListAsync(cancellationToken);
}
