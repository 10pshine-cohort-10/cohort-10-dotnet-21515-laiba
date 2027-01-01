using TaskManagement.Application.DTOs.Categories;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Read access to the seeded task categories.
/// </summary>
public interface ICategoryRepository
{
    Task<bool> ExistsAsync(Guid categoryId, CancellationToken cancellationToken);

    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken);
}
