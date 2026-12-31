namespace CoreX.Aegis.Identity;

/// <summary>Policy names required for identity and role administration operations.</summary>
public static class IdentityManagementPolicies
{
    /// <summary>Permission to create users.</summary>
    public const string CreateUser = "aegis.users.create";
    /// <summary>Permission to read a user.</summary>
    public const string ReadUser = "aegis.users.read";
    /// <summary>Permission to list users.</summary>
    public const string ListUsers = "aegis.users.list";
    /// <summary>Permission to update a user.</summary>
    public const string UpdateUser = "aegis.users.update";
    /// <summary>Permission to delete a user.</summary>
    public const string DeleteUser = "aegis.users.delete";
    /// <summary>Permission to create roles.</summary>
    public const string CreateRole = "aegis.roles.create";
    /// <summary>Permission to read a role.</summary>
    public const string ReadRole = "aegis.roles.read";
    /// <summary>Permission to list roles.</summary>
    public const string ListRoles = "aegis.roles.list";
    /// <summary>Permission to update a role.</summary>
    public const string UpdateRole = "aegis.roles.update";
    /// <summary>Permission to delete a role.</summary>
    public const string DeleteRole = "aegis.roles.delete";
    /// <summary>Permission to assign or revoke roles on a user.</summary>
    public const string ManageUserRoles = "aegis.users.roles.manage";
}
