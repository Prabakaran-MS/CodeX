using System;
using System.Linq;
using System.Security.Claims;
using CoreX.Aegis.Authentication;
using CoreX.Aegis.Identity;
using Xunit;

namespace CoreX.Aegis.Tests.Identity;

public sealed class IdentityContractTests
{
    [Fact]
    public void UserPrincipal_ExposesClaimsRolesAndPermissionsAsDefensiveCopies()
    {
        var nameClaim = new Claim(ClaimTypes.Name, "Ada");
        var roleClaim = new Claim(ClaimTypes.Role, "Administrator");
        var permissionClaim = new Claim(AegisClaimTypes.Permission, "users.read");
        nameClaim.Properties["source"] = "provider";

        var principal = new UserPrincipal(
            "user-1",
            IdentityType.User,
            isAuthenticated: true,
            new[] { nameClaim, roleClaim, permissionClaim });

        nameClaim.Properties["source"] = "changed-after-construction";
        Claim exposedNameClaim = principal.Claims.Single(claim => claim.Type == ClaimTypes.Name);
        exposedNameClaim.Properties["source"] = "changed-through-getter";

        Assert.Equal("Ada", principal.Name);
        Assert.True(principal.IsInRole("Administrator"));
        Assert.True(principal.HasPermission("users.read"));
        Assert.Equal("provider", principal.Claims.Single(claim => claim.Type == ClaimTypes.Name).Properties["source"]);
        Assert.False(principal.HasPermission("users.write"));
    }

    [Fact]
    public void AnonymousPrincipal_IsUnauthenticatedAndHasNoIdentifier()
    {
        UserPrincipal principal = UserPrincipal.Anonymous;

        Assert.Equal(IdentityType.Anonymous, principal.IdentityType);
        Assert.False(principal.IsAuthenticated);
        Assert.Null(principal.IdentityId);
        Assert.Empty(principal.Claims);
    }

    [Fact]
    public void AuthenticationResult_RequiresAuthenticatedPrincipalForSuccess()
    {
        var principal = new UserPrincipal("user-1", IdentityType.User, isAuthenticated: true);

        AuthenticationResult success = AuthenticationResult.Success(principal);
        AuthenticationResult failure = AuthenticationResult.Failure(AuthenticationStatus.InvalidToken);

        Assert.True(success.Succeeded);
        Assert.Same(principal, success.Principal);
        Assert.False(failure.Succeeded);
        Assert.Equal(AuthenticationStatus.InvalidToken, failure.Status);
        Assert.Null(failure.Principal);
        Assert.Throws<ArgumentException>(() => AuthenticationResult.Success(UserPrincipal.Anonymous));
    }
}
