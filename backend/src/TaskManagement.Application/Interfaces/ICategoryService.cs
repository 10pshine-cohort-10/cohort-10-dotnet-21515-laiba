using TaskManagement.Application.DTOs.Categories;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Read-only category queries.
/// </summary>
public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken);
}
