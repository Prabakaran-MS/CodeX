namespace CoreX.Aegis.Identity;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authorization;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.Aegis.Identity.Management;

/// <summary>Performs user and role CRUD only after explicit policy authorization.</summary>
public sealed class IdentityManagementService
{
    private readonly IIdentityDirectory _directory;
    private readonly IAuthorizationService _authorizationService;

    /// <summary>Creates the service with a persistence provider and authorization evaluator.</summary>
    public IdentityManagementService(
        IIdentityDirectory directory,
        IAuthorizationService authorizationService)
    {
        _directory = directory ?? throw new ArgumentNullException(nameof(directory));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    /// <summary>Creates an enabled user account after authorization.</summary>
    public async Task<IdentityManagementResult<UserAccount>> CreateUserAsync(
        UserPrincipal actor,
        string userName,
        CancellationToken cancellationToken = default)
    {
        if (!await IsAuthorizedAsync(actor, IdentityManagementPolicies.CreateUser, userName, "create", cancellationToken)
                .ConfigureAwait(false))
        {
            return Forbidden<UserAccount>();
        }

        if (string.IsNullOrWhiteSpace(userName))
        {
            return Failure<UserAccount>(IdentityManagementStatus.ValidationFailed);
        }

        var user = new UserAccount(Guid.NewGuid().ToString("N"), userName, isEnabled: true);
        return await _directory.CreateUserAsync(user, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Gets a user by identifier after authorization.</summary>
    public Task<IdentityManagementResult<UserAccount>> GetUserAsync(
        UserPrincipal actor,
        string userId,
        CancellationToken cancellationToken = default) =>
        AuthorizedAsync(actor, IdentityManagementPolicies.ReadUser, userId, "read",
            () => _directory.GetUserAsync(userId, cancellationToken), cancellationToken);

    /// <summary>Lists users after authorization.</summary>
    public Task<IdentityManagementResult<IReadOnlyList<UserAccount>>> ListUsersAsync(
        UserPrincipal actor,
        CancellationToken cancellationToken = default) =>
        AuthorizedAsync(actor, IdentityManagementPolicies.ListUsers, null, "list",
            () => _directory.ListUsersAsync(cancellationToken), cancellationToken);

    /// <summary>Changes a user's name and enabled status while preserving role assignments.</summary>
    public async Task<IdentityManagementResult<UserAccount>> UpdateUserAsync(
        UserPrincipal actor,
        string userId,
        string userName,
        bool isEnabled,
        CancellationToken cancellationToken = default)
    {
        if (!await IsAuthorizedAsync(actor, IdentityManagementPolicies.UpdateUser, userId, "update", cancellationToken)
                .ConfigureAwait(false))
        {
            return Forbidden<UserAccount>();
        }

        if (string.IsNullOrWhiteSpace(userName))
        {
            return Failure<UserAccount>(IdentityManagementStatus.ValidationFailed);
        }

        IdentityManagementResult<UserAccount> existing =
            await _directory.GetUserAsync(userId, cancellationToken).ConfigureAwait(false);
        if (!existing.Succeeded || existing.Value is null)
        {
            return Failure<UserAccount>(existing.Status);
        }

        var updated = new UserAccount(existing.Value.Id, userName, isEnabled, existing.Value.RoleNames);
        return await _directory.UpdateUserAsync(updated, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Deletes a user by identifier after authorization.</summary>
    public Task<IdentityManagementResult<bool>> DeleteUserAsync(
        UserPrincipal actor,
        string userId,
        CancellationToken cancellationToken = default) =>
        AuthorizedAsync(actor, IdentityManagementPolicies.DeleteUser, userId, "delete",
            () => _directory.DeleteUserAsync(userId, cancellationToken), cancellationToken);

    /// <summary>Creates a role with the specified permissions after authorization.</summary>
    public async Task<IdentityManagementResult<RoleDefinition>> CreateRoleAsync(
        UserPrincipal actor,
        string roleName,
        IEnumerable<string> permissions,
        CancellationToken cancellationToken = default)
    {
        if (!await IsAuthorizedAsync(actor, IdentityManagementPolicies.CreateRole, roleName, "create", cancellationToken)
                .ConfigureAwait(false))
        {
            return Forbidden<RoleDefinition>();
        }

        if (string.IsNullOrWhiteSpace(roleName) || permissions is null)
        {
            return Failure<RoleDefinition>(IdentityManagementStatus.ValidationFailed);
        }

        RoleDefinition role;
        try
        {
            role = new RoleDefinition(roleName, permissions);
        }
        catch (ArgumentException)
        {
            return Failure<RoleDefinition>(IdentityManagementStatus.ValidationFailed);
        }

        return await _directory.CreateRoleAsync(role, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Gets a role by name after authorization.</summary>
    public Task<IdentityManagementResult<RoleDefinition>> GetRoleAsync(
        UserPrincipal actor,
        string roleName,
        CancellationToken cancellationToken = default) =>
        AuthorizedAsync(actor, IdentityManagementPolicies.ReadRole, roleName, "read",
            () => _directory.GetRoleAsync(roleName, cancellationToken), cancellationToken);

    /// <summary>Lists role definitions after authorization.</summary>
    public Task<IdentityManagementResult<IReadOnlyList<RoleDefinition>>> ListRolesAsync(
        UserPrincipal actor,
        CancellationToken cancellationToken = default) =>
        AuthorizedAsync(actor, IdentityManagementPolicies.ListRoles, null, "list",
            () => _directory.ListRolesAsync(cancellationToken), cancellationToken);

    /// <summary>Replaces a role's permissions after authorization.</summary>
    public async Task<IdentityManagementResult<RoleDefinition>> UpdateRoleAsync(
        UserPrincipal actor,
        string roleName,
        IEnumerable<string> permissions,
        CancellationToken cancellationToken = default)
    {
        if (!await IsAuthorizedAsync(actor, IdentityManagementPolicies.UpdateRole, roleName, "update", cancellationToken)
                .ConfigureAwait(false))
        {
            return Forbidden<RoleDefinition>();
        }

        if (string.IsNullOrWhiteSpace(roleName) || permissions is null)
        {
            return Failure<RoleDefinition>(IdentityManagementStatus.ValidationFailed);
        }

        RoleDefinition role;
        try
        {
            role = new RoleDefinition(roleName, permissions);
        }
        catch (ArgumentException)
        {
            return Failure<RoleDefinition>(IdentityManagementStatus.ValidationFailed);
        }

        return await _directory.UpdateRoleAsync(role, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Deletes a role if it is not assigned to a user.</summary>
    public Task<IdentityManagementResult<bool>> DeleteRoleAsync(
        UserPrincipal actor,
        string roleName,
        CancellationToken cancellationToken = default) =>
        AuthorizedAsync(actor, IdentityManagementPolicies.DeleteRole, roleName, "delete",
            () => _directory.DeleteRoleAsync(roleName, cancellationToken), cancellationToken);

    /// <summary>Assigns an existing role to an existing user after authorization.</summary>
    public Task<IdentityManagementResult<UserAccount>> AssignRoleAsync(
        UserPrincipal actor,
        string userId,
        string roleName,
        CancellationToken cancellationToken = default) =>
        AuthorizedAsync(actor, IdentityManagementPolicies.ManageUserRoles, userId, "assign-role",
            () => _directory.AssignRoleAsync(userId, roleName, cancellationToken), cancellationToken);

    /// <summary>Revokes a role from a user after authorization.</summary>
    public Task<IdentityManagementResult<UserAccount>> RevokeRoleAsync(
        UserPrincipal actor,
        string userId,
        string roleName,
        CancellationToken cancellationToken = default) =>
        AuthorizedAsync(actor, IdentityManagementPolicies.ManageUserRoles, userId, "revoke-role",
            () => _directory.RevokeRoleAsync(userId, roleName, cancellationToken), cancellationToken);

    private async Task<IdentityManagementResult<T>> AuthorizedAsync<T>(
        UserPrincipal actor,
        string policyName,
        object? resource,
        string operation,
        Func<Task<IdentityManagementResult<T>>> action,
        CancellationToken cancellationToken)
    {
        if (!await IsAuthorizedAsync(actor, policyName, resource, operation, cancellationToken).ConfigureAwait(false))
        {
            return Forbidden<T>();
        }

        return await action().ConfigureAwait(false);
    }

    private async Task<bool> IsAuthorizedAsync(
        UserPrincipal actor,
        string policyName,
        object? resource,
        string operation,
        CancellationToken cancellationToken)
    {
        if (actor is null)
        {
            throw new ArgumentNullException(nameof(actor));
        }

        if (!actor.IsAuthenticated)
        {
            return false;
        }

        AuthorizationResult result = await _authorizationService
            .AuthorizeAsync(actor, new AuthorizationRequest(policyName, resource, operation), cancellationToken)
            .ConfigureAwait(false);
        return result.Succeeded;
    }

    private static IdentityManagementResult<T> Forbidden<T>() =>
        Failure<T>(IdentityManagementStatus.Forbidden);

    private static IdentityManagementResult<T> Failure<T>(IdentityManagementStatus status) =>
        IdentityManagementResult<T>.Failure(status);
}
