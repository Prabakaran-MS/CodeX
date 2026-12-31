namespace CoreX.Vectra.Contracts;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

internal static class ContractSnapshot
{
    public static IReadOnlyList<T> List<T>(IEnumerable<T> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return Array.AsReadOnly(values.ToArray());
    }

    public static IReadOnlyDictionary<string, T> Dictionary<T>(IEnumerable<KeyValuePair<string, T>> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new ReadOnlyDictionary<string, T>(
            values.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal));
    }
}
