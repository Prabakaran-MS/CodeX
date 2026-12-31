namespace CoreX.Vectra.Binding;

using System;
using System.Globalization;
using System.Text.Json;
using CoreX.Vectra.Contracts.Abstractions;

/// <summary>Converts common scalar values using invariant culture.</summary>
public sealed class TypeConverter : IParameterValueConverter
{
    /// <inheritdoc />
    public bool CanConvert(Type targetType)
    {
        ArgumentNullException.ThrowIfNull(targetType);
        Type type = Nullable.GetUnderlyingType(targetType) ?? targetType;
        return type.IsEnum || type == typeof(string) || type == typeof(bool) ||
            type == typeof(byte) || type == typeof(sbyte) ||
            type == typeof(short) || type == typeof(ushort) ||
            type == typeof(int) || type == typeof(uint) ||
            type == typeof(long) || type == typeof(ulong) ||
            type == typeof(float) || type == typeof(double) || type == typeof(decimal);
    }

    /// <inheritdoc />
    public bool TryConvert(object? value, Type targetType, out object? converted, out string? error)
    {
        ArgumentNullException.ThrowIfNull(targetType);
        converted = null;
        error = null;
        Type type = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (!CanConvert(targetType))
        {
            error = $"Type '{targetType.Name}' is not supported.";
            return false;
        }

        if (value is JsonElement element)
        {
            value = element.ValueKind switch
            {
                JsonValueKind.Null => null,
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => element.GetRawText(),
                _ => element
            };
        }

        if (value is null)
        {
            if (!targetType.IsValueType || Nullable.GetUnderlyingType(targetType) is not null)
                return true;
            error = $"A null value is not valid for '{targetType.Name}'.";
            return false;
        }

        if (type.IsInstanceOfType(value))
        {
            converted = value;
            return true;
        }

        string? text = value switch
        {
            string stringValue => stringValue,
            bool boolValue => boolValue.ToString(),
            IFormattable formattable when value.GetType().IsPrimitive || value is decimal || value.GetType().IsEnum =>
                formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => null
        };
        if (text is null)
        {
            error = $"The supplied value cannot be converted to '{targetType.Name}'.";
            return false;
        }

        const NumberStyles integers = NumberStyles.Integer;
        const NumberStyles floating = NumberStyles.Float;
        IFormatProvider culture = CultureInfo.InvariantCulture;
        if (type == typeof(string)) converted = text;
        else if (type == typeof(bool) && bool.TryParse(text, out bool boolean)) converted = boolean;
        else if (type == typeof(byte) && byte.TryParse(text, integers, culture, out byte unsignedByte)) converted = unsignedByte;
        else if (type == typeof(sbyte) && sbyte.TryParse(text, integers, culture, out sbyte signedByte)) converted = signedByte;
        else if (type == typeof(short) && short.TryParse(text, integers, culture, out short signedShort)) converted = signedShort;
        else if (type == typeof(ushort) && ushort.TryParse(text, integers, culture, out ushort unsignedShort)) converted = unsignedShort;
        else if (type == typeof(int) && int.TryParse(text, integers, culture, out int signedInt)) converted = signedInt;
        else if (type == typeof(uint) && uint.TryParse(text, integers, culture, out uint unsignedInt)) converted = unsignedInt;
        else if (type == typeof(long) && long.TryParse(text, integers, culture, out long signedLong)) converted = signedLong;
        else if (type == typeof(ulong) && ulong.TryParse(text, integers, culture, out ulong unsignedLong)) converted = unsignedLong;
        else if (type == typeof(float) && float.TryParse(text, floating, culture, out float single)) converted = single;
        else if (type == typeof(double) && double.TryParse(text, floating, culture, out double doubleValue)) converted = doubleValue;
        else if (type == typeof(decimal) && decimal.TryParse(text, floating, culture, out decimal decimalValue)) converted = decimalValue;
        else if (type.IsEnum && Enum.TryParse(type, text, true, out object? enumValue)) converted = enumValue;

        if (converted is not null)
            return true;

        error = $"The supplied value is not a valid '{targetType.Name}'.";
        return false;
    }
}