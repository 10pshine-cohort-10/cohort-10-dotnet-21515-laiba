using FluentAssertions;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Constants;

namespace TaskManagement.UnitTests.Application.Validators;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _sut = new();

    [Fact]
    public void Validate_ValidRequest_IsValid()
    {
        var result = _sut.Validate(new RegisterRequest("Jane", "jane@example.com", "Str0ng!Pass"));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "jane@example.com", "Str0ng!Pass", nameof(RegisterRequest.Name))]
    [InlineData("Jane", "", "Str0ng!Pass", nameof(RegisterRequest.Email))]
    [InlineData("Jane", "not-an-email", "Str0ng!Pass", nameof(RegisterRequest.Email))]
    [InlineData("Jane", "jane@example.com", "", nameof(RegisterRequest.Password))]
    [InlineData("Jane", "jane@example.com", "Sh0rt!", nameof(RegisterRequest.Password))]
    public void Validate_InvalidField_ReturnsErrorForThatField(
        string name,
        string email,
        string password,
        string expectedProperty)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(expectedProperty);

        var result = _sut.Validate(new RegisterRequest(name, email, password));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == expectedProperty);
    }

    [Fact]
    public void Validate_NameTooLong_ReturnsNameError()
    {
        var name = new string('a', UserConstraints.NameMaxLength + 1);

        var result = _sut.Validate(new RegisterRequest(name, "jane@example.com", "Str0ng!Pass"));

        result.Errors.Should().ContainSingle(e => e.PropertyName == nameof(RegisterRequest.Name));
    }
}
