using FluentAssertions;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Profile;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Constants;

namespace TaskManagement.UnitTests.Application.Validators;

public class UpdateProfileRequestValidatorTests
{
    private readonly UpdateProfileRequestValidator _sut = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("+44 20 7946 0958")]
    [InlineData("(020) 7946-0958")]
    [InlineData("0300.123.4567")]
    public void Validate_NoPhoneOrWellFormedPhone_IsValid(string? phoneNumber)
    {
        var request = new UpdateProfileRequest("Jane", "Writes the release notes.", phoneNumber);

        _sut.Validate(request).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("call me")]
    [InlineData("+44 20 7946 0958 ext 12")]
    [InlineData("++4420794609")]
    public void Validate_MalformedPhone_ReturnsPhoneError(string phoneNumber)
    {
        ArgumentNullException.ThrowIfNull(phoneNumber);

        _sut.Validate(new UpdateProfileRequest("Jane", null, phoneNumber)).Errors
            .Should().ContainSingle(e =>
                e.PropertyName == nameof(UpdateProfileRequest.PhoneNumber)
                && e.ErrorMessage == ErrorMessages.InvalidPhoneNumber);
    }

    [Theory]
    [InlineData("")]
    [InlineData("+")]
    public void Validate_PhoneAtMaximumLength_IsValid(string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        var phoneNumber = prefix + new string('1', UserConstraints.PhoneNumberMaxLength - prefix.Length);

        _sut.Validate(new UpdateProfileRequest("Jane", null, phoneNumber)).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("+")]
    public void Validate_PhoneAboveMaximumLength_ReturnsPhoneError(string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        var phoneNumber = prefix + new string('1', UserConstraints.PhoneNumberMaxLength + 1 - prefix.Length);

        _sut.Validate(new UpdateProfileRequest("Jane", null, phoneNumber)).Errors
            .Should().ContainSingle(e =>
                e.PropertyName == nameof(UpdateProfileRequest.PhoneNumber)
                && e.ErrorMessage == ErrorMessages.InvalidPhoneNumber);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankName_ReturnsNameError(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        _sut.Validate(new UpdateProfileRequest(name, null, null)).Errors
            .Should().ContainSingle(e => e.PropertyName == nameof(UpdateProfileRequest.Name));
    }

    [Fact]
    public void Validate_NameAboveMaximumLength_ReturnsNameError()
    {
        var request = new UpdateProfileRequest(new string('a', UserConstraints.NameMaxLength + 1), null, null);

        _sut.Validate(request).Errors.Should().ContainSingle(e => e.PropertyName == nameof(UpdateProfileRequest.Name));
    }

    [Fact]
    public void Validate_BioAtMaximumLength_IsValid()
    {
        var request = new UpdateProfileRequest("Jane", new string('a', UserConstraints.BioMaxLength), null);

        _sut.Validate(request).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_BioAboveMaximumLength_ReturnsBioError()
    {
        var request = new UpdateProfileRequest("Jane", new string('a', UserConstraints.BioMaxLength + 1), null);

        _sut.Validate(request).Errors.Should().ContainSingle(e => e.PropertyName == nameof(UpdateProfileRequest.Bio));
    }
}
