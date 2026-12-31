namespace CoreX.Aegis.Identity.Management;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Immutable user account metadata managed by Aegis; contains no credentials.</summary>
public sealed class UserAccount
{
    private readonly string[] _roleNames;

    /// <summary>Creates a user account with the supplied identifier, name, and status.</summary>
    public UserAccount(string id, string userName, bool isEnabled, IEnumerable<string>? roleNames = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("A user identifier is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(userName))
        {
            throw new ArgumentException("A user name is required.", nameof(userName));
        }

        string[] copiedRoleNames = roleNames?.ToArray() ?? Array.Empty<string>();
        if (copiedRoleNames.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Role names cannot be empty.", nameof(roleNames));
        }

        if (copiedRoleNames.Distinct(StringComparer.OrdinalIgnoreCase).Count() != copiedRoleNames.Length)
        {
            throw new ArgumentException("Role names must be unique, ignoring case.", nameof(roleNames));
        }

        Id = id;
        UserName = userName.Trim();
        IsEnabled = isEnabled;
        _roleNames = copiedRoleNames;
    }

    /// <summary>Gets the stable user identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the display/login name; authentication policy is provider-defined.</summary>
    public string UserName { get; }

    /// <summary>Gets whether the account is enabled.</summary>
    public bool IsEnabled { get; }

    /// <summary>Gets the immutable names of roles assigned to the account.</summary>
    public IReadOnlyList<string> RoleNames => Array.AsReadOnly((string[])_roleNames.Clone());
}
