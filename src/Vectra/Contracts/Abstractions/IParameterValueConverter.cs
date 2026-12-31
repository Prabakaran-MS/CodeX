namespace CoreX.Vectra.Contracts.Abstractions;

using System;

/// <summary>Converts a supplied value to a supported parameter type.</summary>
public interface IParameterValueConverter
{
    /// <summary>Determines whether this converter supports the target type.</summary>
    bool CanConvert(Type targetType);

    /// <summary>Attempts conversion and returns a caller-safe error message on failure.</summary>
    bool TryConvert(object? value, Type targetType, out object? converted, out string? error);
}
