using FluentAssertions;
using TaskManagement.Application.DTOs.Tasks;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Constants;
using TaskManagement.Domain.Enums;

namespace TaskManagement.UnitTests.Application.Validators;

public class SaveTaskRequestValidatorTests
{
    private static readonly SaveTaskRequest Valid =
        new("Write report", null, TaskPriority.High, null, Guid.NewGuid(), null);

    private readonly SaveTaskRequestValidator _sut = new();

    [Fact]
    public void Validate_ValidRequest_IsValid()
    {
        _sut.Validate(Valid).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_EmptyTitle_ReturnsTitleError()
    {
        _sut.Validate(Valid with { Title = "" }).Errors
            .Should().ContainSingle(e => e.PropertyName == nameof(SaveTaskRequest.Title));
    }

    [Fact]
    public void Validate_TitleTooLong_ReturnsTitleError()
    {
        var request = Valid with { Title = new string('a', TaskConstraints.TitleMaxLength + 1) };

        _sut.Validate(request).Errors.Should().ContainSingle(e => e.PropertyName == nameof(SaveTaskRequest.Title));
    }

    [Fact]
    public void Validate_DescriptionTooLong_ReturnsDescriptionError()
    {
        var request = Valid with { Description = new string('a', TaskConstraints.DescriptionMaxLength + 1) };

        _sut.Validate(request).Errors.Should().ContainSingle(e => e.PropertyName == nameof(SaveTaskRequest.Description));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    public void Validate_MissingOrUnknownPriority_ReturnsPriorityError(int priority)
    {
        var request = Valid with { Priority = (TaskPriority)priority };

        _sut.Validate(request).Errors.Should().ContainSingle(e => e.PropertyName == nameof(SaveTaskRequest.Priority));
    }

    [Fact]
    public void Validate_EmptyCategory_ReturnsCategoryError()
    {
        _sut.Validate(Valid with { CategoryId = Guid.Empty }).Errors
            .Should().ContainSingle(e => e.PropertyName == nameof(SaveTaskRequest.CategoryId));
    }

    [Fact]
    public void Validate_EmptyAssigneeGuid_ReturnsAssigneeError()
    {
        _sut.Validate(Valid with { AssignedToUserId = Guid.Empty }).Errors
            .Should().ContainSingle(e => e.PropertyName == nameof(SaveTaskRequest.AssignedToUserId));
    }
}
