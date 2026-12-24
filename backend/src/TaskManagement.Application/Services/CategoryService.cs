using TaskManagement.Application.DTOs.Categories;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Application.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        ArgumentNullException.ThrowIfNull(categoryRepository);

        _categoryRepository = categoryRepository;
    }

    public Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        _categoryRepository.GetAllAsync(cancellationToken);
}
