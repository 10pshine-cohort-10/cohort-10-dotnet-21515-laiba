using FluentAssertions;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Tasks;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Constants;
using TaskManagement.Domain.Enums;

namespace TaskManagement.UnitTests.Application.Validators;

public class TaskQueryValidatorTests
{
    private readonly TaskQueryValidator _sut = new();

    [Fact]
    public void Validate_DefaultsWithFilters_IsValid()
    {
        var query = new TaskQuery { Status = TaskItemStatus.Pending, Priority = TaskPriority.Low, CategoryId = Guid.NewGuid() };

        _sut.Validate(query).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_PageSizeAboveMaximum_ReturnsPageSizeError()
    {
        var query = new TaskQuery { PageSize = PaginationQuery.MaxPageSize + 1 };

        _sut.Validate(query).Errors.Should().ContainSingle(e => e.PropertyName == nameof(TaskQuery.PageSize));
    }

    [Fact]
    public void Validate_PageAboveMaximum_ReturnsPageError()
    {
        var query = new TaskQuery { Page = PaginationQuery.MaxPage + 1 };

        _sut.Validate(query).Errors.Should().ContainSingle(e => e.PropertyName == nameof(TaskQuery.Page));
    }

    [Fact]
    public void Validate_SearchAtMaximumLength_IsValid()
    {
        var query = new TaskQuery { Search = new string('a', TaskConstraints.TitleMaxLength) };

        _sut.Validate(query).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_SearchLongerThanTitleMaximum_ReturnsSearchError()
    {
        var query = new TaskQuery { Search = new string('a', TaskConstraints.TitleMaxLength + 1) };

        _sut.Validate(query).Errors.Should().ContainSingle(e => e.PropertyName == nameof(TaskQuery.Search));
    }

    [Fact]
    public void Validate_UnknownStatusAndPriority_ReturnsBothErrors()
    {
        var query = new TaskQuery { Status = (TaskItemStatus)9, Priority = (TaskPriority)9 };

        _sut.Validate(query).Errors.Select(e => e.PropertyName)
            .Should().BeEquivalentTo(nameof(TaskQuery.Status), nameof(TaskQuery.Priority));
    }
}
