namespace CoreX.Aegis.Identity.Management;

/// <summary>Outcome category for a user, role, or role-assignment management operation.</summary>
public enum IdentityManagementStatus
{
    /// <summary>The operation completed.</summary>
    Succeeded,
    /// <summary>The caller is not authorized to perform the operation.</summary>
    Forbidden,
    /// <summary>The requested user or role does not exist.</summary>
    NotFound,
    /// <summary>The requested user or role already exists.</summary>
    AlreadyExists,
    /// <summary>The operation conflicts with current assignments or state.</summary>
    Conflict,
    /// <summary>The supplied management data is invalid.</summary>
    ValidationFailed
}
