using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.UnitTests.Common;

namespace TaskManagement.UnitTests.Infrastructure.Identity;

public class JwtTokenServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly JwtOptions _options = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SigningKey = "test-signing-key-that-is-at-least-32-bytes-long!",
        AccessTokenLifetimeMinutes = 60,
    };

    [Fact]
    public async Task CreateAccessToken_User_ReturnsSignedTokenWithIdRoleSessionStampIssuerAudienceAndLifetime()
    {
        var user = new AuthenticatedUser(new UserDto(Guid.NewGuid(), "Jane", "jane@example.com", Roles.Admin), "stamp-1");
        var sut = new JwtTokenService(Options.Create(_options), new FixedTimeProvider(Now));

        var response = sut.CreateAccessToken(user);

        response.TokenType.Should().Be("Bearer");
        response.ExpiresAtUtc.Should().Be(Now.UtcDateTime.AddMinutes(60));

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(
            response.AccessToken,
            new TokenValidationParameters
            {
                ValidIssuer = _options.Issuer,
                ValidAudience = _options.Audience,
                IssuerSigningKey = _options.CreateSigningKey(),
                ValidateLifetime = false,
            });

        validation.IsValid.Should().BeTrue();
        validation.Claims[AppClaimTypes.UserId].Should().Be(user.User.Id.ToString());
        validation.Claims[AppClaimTypes.Role].Should().Be(Roles.Admin);
        validation.Claims[AppClaimTypes.SessionStamp].Should().Be("stamp-1");
        validation.SecurityToken.ValidTo.Should().Be(Now.UtcDateTime.AddMinutes(60));
    }
}
