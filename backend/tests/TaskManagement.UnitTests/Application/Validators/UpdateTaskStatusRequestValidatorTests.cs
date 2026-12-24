using FluentAssertions;
using TaskManagement.Application.DTOs.Tasks;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Enums;

namespace TaskManagement.UnitTests.Application.Validators;

public class UpdateTaskStatusRequestValidatorTests
{
    private readonly UpdateTaskStatusRequestValidator _sut = new();

    [Theory]
    [InlineData(TaskItemStatus.Pending)]
    [InlineData(TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Completed)]
    public void Validate_KnownStatus_IsValid(TaskItemStatus status)
    {
        _sut.Validate(new UpdateTaskStatusRequest(status)).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Validate_MissingOrUnknownStatus_ReturnsStatusError(int status)
    {
        _sut.Validate(new UpdateTaskStatusRequest((TaskItemStatus)status)).Errors
            .Should().ContainSingle(e => e.PropertyName == nameof(UpdateTaskStatusRequest.Status));
    }
}
