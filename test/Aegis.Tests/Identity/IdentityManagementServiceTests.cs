using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authorization;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.Aegis.Identity;
using CoreX.Aegis.Identity.Management;
using CoreX.Aegis.Identity.Storage;
using Xunit;

namespace CoreX.Aegis.Tests.Identity;

public sealed class IdentityManagementServiceTests
{
    [Fact]
    public async Task UserAndRoleCrud_EnforcesAssignmentIntegrity()
    {
        var directory = new InMemoryIdentityDirectory();
        var service = new IdentityManagementService(directory, new PermissionAuthorizationService());
        UserPrincipal actor = CreateAdmin();

        IdentityManagementResult<RoleDefinition> createdRole = await service.CreateRoleAsync(
            actor, "Operator", new[] { "device.read", "device.execute" });
        Assert.True(createdRole.Succeeded);
        Assert.True((await service.GetRoleAsync(actor, "Operator")).Succeeded);
        IdentityManagementResult<RoleDefinition> updatedRole = await service.UpdateRoleAsync(
            actor, "Operator", new[] { "device.read" });
        Assert.True(updatedRole.Succeeded);
        Assert.Equal(new[] { "device.read" }, Assert.IsType<RoleDefinition>(updatedRole.Value).Permissions);

        IdentityManagementResult<UserAccount> createdUser = await service.CreateUserAsync(actor, "alex");
        Assert.True(createdUser.Succeeded);
        UserAccount user = Assert.IsType<UserAccount>(createdUser.Value);
        Assert.Equal(IdentityManagementStatus.AlreadyExists,
            (await service.CreateUserAsync(actor, "ALEX")).Status);
        Assert.Equal(user.Id, Assert.IsType<UserAccount>((await service.GetUserAsync(actor, user.Id)).Value).Id);
        Assert.Equal(user.Id, Assert.IsType<UserAccount>((await directory.FindUserAsync("Alex")).Value).Id);

        IdentityManagementResult<UserAccount> assigned = await service.AssignRoleAsync(actor, user.Id, "Operator");
        Assert.True(assigned.Succeeded);
        Assert.Contains("Operator", Assert.IsType<UserAccount>(assigned.Value).RoleNames);

        IdentityManagementResult<bool> roleDeleteWhileAssigned = await service.DeleteRoleAsync(actor, "Operator");
        Assert.Equal(IdentityManagementStatus.Conflict, roleDeleteWhileAssigned.Status);

        IdentityManagementResult<UserAccount> updated = await service.UpdateUserAsync(
            actor, user.Id, "alexandra", isEnabled: false);
        Assert.True(updated.Succeeded);
        Assert.Equal("alexandra", Assert.IsType<UserAccount>(updated.Value).UserName);
        Assert.False(Assert.IsType<UserAccount>(updated.Value).IsEnabled);
        Assert.Contains("Operator", Assert.IsType<UserAccount>(updated.Value).RoleNames);

        IdentityManagementResult<IReadOnlyList<UserAccount>> users = await service.ListUsersAsync(actor);
        Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<UserAccount>>(users.Value));
        IdentityManagementResult<IReadOnlyList<RoleDefinition>> roles = await service.ListRolesAsync(actor);
        Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<RoleDefinition>>(roles.Value));

        IdentityManagementResult<UserAccount> revoked = await service.RevokeRoleAsync(actor, user.Id, "Operator");
        Assert.True(revoked.Succeeded);
        Assert.Empty(Assert.IsType<UserAccount>(revoked.Value).RoleNames);

        Assert.True((await service.DeleteRoleAsync(actor, "Operator")).Succeeded);
        Assert.True((await service.DeleteUserAsync(actor, user.Id)).Succeeded);
        Assert.Equal(IdentityManagementStatus.NotFound, (await service.GetUserAsync(actor, user.Id)).Status);
    }

    [Fact]
    public async Task UnauthorizedActor_CannotCreateUsers()
    {
        var directory = new InMemoryIdentityDirectory();
        var service = new IdentityManagementService(directory, new PermissionAuthorizationService());
        var actor = new UserPrincipal("viewer-1", IdentityType.User, true,
            new[] { new Claim(ClaimTypes.Name, "viewer") });

        IdentityManagementResult<UserAccount> result = await service.CreateUserAsync(actor, "blocked");

        Assert.Equal(IdentityManagementStatus.Forbidden, result.Status);
        Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<UserAccount>>(
            (await directory.ListUsersAsync()).Value));
    }

    private static UserPrincipal CreateAdmin() => new UserPrincipal(
        "admin-1",
        IdentityType.User,
        true,
        new[] { new Claim(AegisClaimTypes.Permission, "aegis.manage") });

    private sealed class PermissionAuthorizationService : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(
            UserPrincipal principal,
            AuthorizationRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(principal.HasPermission("aegis.manage")
                ? AuthorizationResult.Allowed()
                : AuthorizationResult.Denied(new[] { new AuthorizationFailure("permission_missing") }));
        }
    }
}
