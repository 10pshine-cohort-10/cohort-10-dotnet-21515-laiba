using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Api.Constants;
using TaskManagement.Application.DTOs.Categories;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Api.Controllers;

/// <summary>
/// Read-only task categories.
/// </summary>
[ApiController]
[Route(ApiRoutes.Categories)]
[Authorize]
[Produces("application/json")]
public sealed class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    /// <summary>
    /// Creates the controller.
    /// </summary>
    public CategoriesController(ICategoryService categoryService)
    {
        ArgumentNullException.ThrowIfNull(categoryService);

        _categoryService = categoryService;
    }

    /// <summary>
    /// Gets all task categories (a small, fixed list).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetCategoriesAsync(cancellationToken);
        return Ok(categories);
    }
}
