using System.Security.Claims;
using FluentAssertions;
using TaskManagement.Api.Extensions;
using TaskManagement.Application.Constants;
using TaskManagement.Domain.Constants;

namespace TaskManagement.UnitTests.Api.Extensions;

public class ClaimsPrincipalExtensionsTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void ToRequestingUser_AdminPrincipal_IsAdminWithNoTaskScope()
    {
        var principal = CreatePrincipal(Roles.Admin);

        var requester = principal.ToRequestingUser();

        requester.UserId.Should().Be(UserId);
        requester.IsAdmin.Should().BeTrue();
        requester.TaskScope.Should().BeNull();
    }

    [Fact]
    public void ToRequestingUser_UserPrincipal_IsScopedToOwnId()
    {
        var principal = CreatePrincipal(Roles.User);

        var requester = principal.ToRequestingUser();

        requester.UserId.Should().Be(UserId);
        requester.IsAdmin.Should().BeFalse();
        requester.TaskScope.Should().Be(UserId);
    }

    // Uses the same claim types as the issued access tokens.
    private static ClaimsPrincipal CreatePrincipal(string role) =>
        new(new ClaimsIdentity(
            [new Claim(AppClaimTypes.UserId, UserId.ToString()), new Claim(AppClaimTypes.Role, role)],
            authenticationType: "Test",
            nameType: AppClaimTypes.UserId,
            roleType: AppClaimTypes.Role));
}
