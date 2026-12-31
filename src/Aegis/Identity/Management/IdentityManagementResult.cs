namespace CoreX.Aegis.Identity.Management;

using System;

/// <summary>Structured outcome of an identity-management operation.</summary>
/// <typeparam name="T">The returned value type.</typeparam>
public sealed class IdentityManagementResult<T>
{
    private IdentityManagementResult(IdentityManagementStatus status, T? value)
    {
        Status = status;
        Value = value;
    }

    /// <summary>Gets the operation status.</summary>
    public IdentityManagementStatus Status { get; }

    /// <summary>Gets whether the operation succeeded.</summary>
    public bool Succeeded => Status == IdentityManagementStatus.Succeeded;

    /// <summary>Gets the operation value on success.</summary>
    public T? Value { get; }

    /// <summary>Creates a successful result.</summary>
    public static IdentityManagementResult<T> Success(T value) =>
        new IdentityManagementResult<T>(IdentityManagementStatus.Succeeded, value);

    /// <summary>Creates a non-success result without sensitive diagnostic details.</summary>
    public static IdentityManagementResult<T> Failure(IdentityManagementStatus status)
    {
        if (status == IdentityManagementStatus.Succeeded || !Enum.IsDefined(typeof(IdentityManagementStatus), status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        return new IdentityManagementResult<T>(status, default);
    }
}
