namespace CoreX.DbNexus.Contracts;

using System;
using System.Data;

/// <summary>A parameterized SQL value with optional explicit database type.</summary>
public sealed class DatabaseParameter
{
    /// <summary>Creates a named SQL parameter.</summary>
    public DatabaseParameter(string name, object? value, DbType? dbType = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A parameter name is required.", nameof(name));
        }

        Name = name;
        Value = value;
        DbType = dbType;
    }

    /// <summary>Gets the parameter name, including any provider-appropriate prefix.</summary>
    public string Name { get; }

    /// <summary>Gets the parameter value; null is sent as database NULL.</summary>
    public object? Value { get; }

    /// <summary>Gets an optional explicit database type.</summary>
    public DbType? DbType { get; }
}
