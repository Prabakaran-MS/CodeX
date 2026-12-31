namespace CoreX.AegisExample.Authorization;

using System;
using CoreX.Aegis.Authorization;

/// <summary>Demo policy requirement for a named permission.</summary>
internal sealed class PermissionRequirement : IAuthorizationRequirement
{
    public PermissionRequirement(string permission)
    {
        if (string.IsNullOrWhiteSpace(permission))
        {
            throw new ArgumentException("A permission is required.", nameof(permission));
        }

        Permission = permission;
    }

    public string Permission { get; }
}
