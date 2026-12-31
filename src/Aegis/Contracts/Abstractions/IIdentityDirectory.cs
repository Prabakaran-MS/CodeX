namespace CoreX.Aegis.Contracts.Abstractions;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Identity.Management;

/// <summary>Provider-neutral persistence contract for user accounts, roles, and assignments.</summary>
/// <remarks>Implementations must make role assignment and deletion operations thread-safe.</remarks>
public interface IIdentityDirectory
{
    /// <summary>Creates a user unless its identifier or user name already exists.</summary>
    Task<IdentityManagementResult<UserAccount>> CreateUserAsync(
        UserAccount user,
        CancellationToken cancellationToken = default);

    /// <summary>Finds a user by stable identifier.</summary>
    Task<IdentityManagementResult<UserAccount>> GetUserAsync(
        string userId,
        CancellationToken cancellationToken = default);

    /// <summary>Finds a user by user name.</summary>
    Task<IdentityManagementResult<UserAccount>> FindUserAsync(
        string userName,
        CancellationToken cancellationToken = default);

    /// <summary>Lists all users as a snapshot.</summary>
    Task<IdentityManagementResult<IReadOnlyList<UserAccount>>> ListUsersAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Updates an existing user account.</summary>
    Task<IdentityManagementResult<UserAccount>> UpdateUserAsync(
        UserAccount user,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a user by stable identifier.</summary>
    Task<IdentityManagementResult<bool>> DeleteUserAsync(
        string userId,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a role unless a role with the same name already exists.</summary>
    Task<IdentityManagementResult<RoleDefinition>> CreateRoleAsync(
        RoleDefinition role,
        CancellationToken cancellationToken = default);

    /// <summary>Finds a role by name.</summary>
    Task<IdentityManagementResult<RoleDefinition>> GetRoleAsync(
        string roleName,
        CancellationToken cancellationToken = default);

    /// <summary>Lists all role definitions as a snapshot.</summary>
    Task<IdentityManagementResult<IReadOnlyList<RoleDefinition>>> ListRolesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Replaces the permissions of an existing role.</summary>
    Task<IdentityManagementResult<RoleDefinition>> UpdateRoleAsync(
        RoleDefinition role,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a role that is not assigned to any user.</summary>
    Task<IdentityManagementResult<bool>> DeleteRoleAsync(
        string roleName,
        CancellationToken cancellationToken = default);

    /// <summary>Assigns an existing role to an existing user.</summary>
    Task<IdentityManagementResult<UserAccount>> AssignRoleAsync(
        string userId,
        string roleName,
        CancellationToken cancellationToken = default);

    /// <summary>Revokes a role assignment from a user.</summary>
    Task<IdentityManagementResult<UserAccount>> RevokeRoleAsync(
        string userId,
        string roleName,
        CancellationToken cancellationToken = default);
}
