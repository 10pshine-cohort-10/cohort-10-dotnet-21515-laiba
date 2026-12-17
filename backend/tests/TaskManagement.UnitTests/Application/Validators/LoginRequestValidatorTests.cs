using FluentAssertions;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.Validators;

namespace TaskManagement.UnitTests.Application.Validators;

public class LoginRequestValidatorTests
{
    private readonly LoginRequestValidator _sut = new();

    [Fact]
    public void Validate_BothCredentialsPresent_IsValid()
    {
        var result = _sut.Validate(new LoginRequest("jane@example.com", "anything"));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "anything", nameof(LoginRequest.Email))]
    [InlineData("jane@example.com", "", nameof(LoginRequest.Password))]
    public void Validate_MissingCredential_ReturnsErrorForThatField(
        string email,
        string password,
        string expectedProperty)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(expectedProperty);

        var result = _sut.Validate(new LoginRequest(email, password));

        result.Errors.Should().ContainSingle(e => e.PropertyName == expectedProperty);
    }
}
