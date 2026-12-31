namespace CoreX.Aegis.Identity.Management;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Immutable role metadata and permissions managed by Aegis.</summary>
public sealed class RoleDefinition
{
    private readonly string[] _permissions;

    /// <summary>Creates a role with a unique name and permission names.</summary>
    public RoleDefinition(string name, IEnumerable<string> permissions)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A role name is required.", nameof(name));
        }

        if (permissions is null)
        {
            throw new ArgumentNullException(nameof(permissions));
        }

        string[] copiedPermissions = permissions.ToArray();
        if (copiedPermissions.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Permission names cannot be empty.", nameof(permissions));
        }

        if (copiedPermissions.Distinct(StringComparer.Ordinal).Count() != copiedPermissions.Length)
        {
            throw new ArgumentException("Permission names must be unique.", nameof(permissions));
        }

        Name = name.Trim();
        _permissions = copiedPermissions;
    }

    /// <summary>Gets the role name.</summary>
    public string Name { get; }

    /// <summary>Gets the immutable permissions granted by this role.</summary>
    public IReadOnlyList<string> Permissions => Array.AsReadOnly((string[])_permissions.Clone());
}
