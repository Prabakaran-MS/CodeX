namespace CoreX.Aegis.Identity.Storage;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.Aegis.Identity.Management;

/// <summary>Thread-safe, process-local identity directory intended for tests and demonstrations.</summary>
/// <remarks>Data is not persisted and is lost when the process exits. Replace this provider for production.</remarks>
public sealed class InMemoryIdentityDirectory : IIdentityDirectory
{
    private readonly object _sync = new object();
    private readonly Dictionary<string, UserAccount> _users = new Dictionary<string, UserAccount>(StringComparer.Ordinal);
    private readonly Dictionary<string, RoleDefinition> _roles = new Dictionary<string, RoleDefinition>(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public Task<IdentityManagementResult<UserAccount>> CreateUserAsync(
        UserAccount user,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            if (_users.ContainsKey(user.Id) || _users.Values.Any(existing =>
                    string.Equals(existing.UserName, user.UserName, StringComparison.OrdinalIgnoreCase)))
            {
                return Task.FromResult(Failure<UserAccount>(IdentityManagementStatus.AlreadyExists));
            }

            foreach (string roleName in user.RoleNames)
            {
                if (!_roles.ContainsKey(roleName))
                {
                    return Task.FromResult(Failure<UserAccount>(IdentityManagementStatus.NotFound));
                }
            }

            _users.Add(user.Id, user);
            return Task.FromResult(IdentityManagementResult<UserAccount>.Success(user));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<UserAccount>> GetUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            return Task.FromResult(_users.TryGetValue(userId, out UserAccount? user)
                ? IdentityManagementResult<UserAccount>.Success(user)
                : Failure<UserAccount>(IdentityManagementStatus.NotFound));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<UserAccount>> FindUserAsync(
        string userName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            UserAccount? user = _users.Values.FirstOrDefault(candidate =>
                string.Equals(candidate.UserName, userName, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(user is null
                ? Failure<UserAccount>(IdentityManagementStatus.NotFound)
                : IdentityManagementResult<UserAccount>.Success(user));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<IReadOnlyList<UserAccount>>> ListUsersAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            UserAccount[] users = _users.Values.OrderBy(user => user.UserName, StringComparer.OrdinalIgnoreCase).ToArray();
            IReadOnlyList<UserAccount> snapshot = Array.AsReadOnly(users);
            return Task.FromResult(IdentityManagementResult<IReadOnlyList<UserAccount>>.Success(snapshot));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<UserAccount>> UpdateUserAsync(
        UserAccount user,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            if (!_users.ContainsKey(user.Id))
            {
                return Task.FromResult(Failure<UserAccount>(IdentityManagementStatus.NotFound));
            }

            if (_users.Values.Any(existing => existing.Id != user.Id &&
                    string.Equals(existing.UserName, user.UserName, StringComparison.OrdinalIgnoreCase)))
            {
                return Task.FromResult(Failure<UserAccount>(IdentityManagementStatus.AlreadyExists));
            }

            foreach (string roleName in user.RoleNames)
            {
                if (!_roles.ContainsKey(roleName))
                {
                    return Task.FromResult(Failure<UserAccount>(IdentityManagementStatus.NotFound));
                }
            }

            _users[user.Id] = user;
            return Task.FromResult(IdentityManagementResult<UserAccount>.Success(user));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<bool>> DeleteUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            return Task.FromResult(_users.Remove(userId)
                ? IdentityManagementResult<bool>.Success(true)
                : Failure<bool>(IdentityManagementStatus.NotFound));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<RoleDefinition>> CreateRoleAsync(
        RoleDefinition role,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            if (!_roles.TryAdd(role.Name, role))
            {
                return Task.FromResult(Failure<RoleDefinition>(IdentityManagementStatus.AlreadyExists));
            }

            return Task.FromResult(IdentityManagementResult<RoleDefinition>.Success(role));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<RoleDefinition>> GetRoleAsync(
        string roleName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            return Task.FromResult(_roles.TryGetValue(roleName, out RoleDefinition? role)
                ? IdentityManagementResult<RoleDefinition>.Success(role)
                : Failure<RoleDefinition>(IdentityManagementStatus.NotFound));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<IReadOnlyList<RoleDefinition>>> ListRolesAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            RoleDefinition[] roles = _roles.Values.OrderBy(role => role.Name, StringComparer.OrdinalIgnoreCase).ToArray();
            IReadOnlyList<RoleDefinition> snapshot = Array.AsReadOnly(roles);
            return Task.FromResult(IdentityManagementResult<IReadOnlyList<RoleDefinition>>.Success(snapshot));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<RoleDefinition>> UpdateRoleAsync(
        RoleDefinition role,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            if (!_roles.ContainsKey(role.Name))
            {
                return Task.FromResult(Failure<RoleDefinition>(IdentityManagementStatus.NotFound));
            }

            _roles[role.Name] = role;
            return Task.FromResult(IdentityManagementResult<RoleDefinition>.Success(role));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<bool>> DeleteRoleAsync(
        string roleName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            if (!_roles.ContainsKey(roleName))
            {
                return Task.FromResult(Failure<bool>(IdentityManagementStatus.NotFound));
            }

            if (_users.Values.Any(user => user.RoleNames.Contains(roleName, StringComparer.OrdinalIgnoreCase)))
            {
                return Task.FromResult(Failure<bool>(IdentityManagementStatus.Conflict));
            }

            _roles.Remove(roleName);
            return Task.FromResult(IdentityManagementResult<bool>.Success(true));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<UserAccount>> AssignRoleAsync(
        string userId,
        string roleName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            if (!_users.TryGetValue(userId, out UserAccount? user) || !_roles.ContainsKey(roleName))
            {
                return Task.FromResult(Failure<UserAccount>(IdentityManagementStatus.NotFound));
            }

            if (user.RoleNames.Contains(roleName, StringComparer.OrdinalIgnoreCase))
            {
                return Task.FromResult(Failure<UserAccount>(IdentityManagementStatus.Conflict));
            }

            var updated = new UserAccount(user.Id, user.UserName, user.IsEnabled, user.RoleNames.Append(roleName));
            _users[user.Id] = updated;
            return Task.FromResult(IdentityManagementResult<UserAccount>.Success(updated));
        }
    }

    /// <inheritdoc />
    public Task<IdentityManagementResult<UserAccount>> RevokeRoleAsync(
        string userId,
        string roleName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            if (!_users.TryGetValue(userId, out UserAccount? user))
            {
                return Task.FromResult(Failure<UserAccount>(IdentityManagementStatus.NotFound));
            }

            if (!user.RoleNames.Contains(roleName, StringComparer.OrdinalIgnoreCase))
            {
                return Task.FromResult(Failure<UserAccount>(IdentityManagementStatus.NotFound));
            }

            string[] remainingRoles = user.RoleNames
                .Where(existingRole => !string.Equals(existingRole, roleName, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            var updated = new UserAccount(user.Id, user.UserName, user.IsEnabled, remainingRoles);
            _users[user.Id] = updated;
            return Task.FromResult(IdentityManagementResult<UserAccount>.Success(updated));
        }
    }

    private static IdentityManagementResult<T> Failure<T>(IdentityManagementStatus status) =>
        IdentityManagementResult<T>.Failure(status);
}
