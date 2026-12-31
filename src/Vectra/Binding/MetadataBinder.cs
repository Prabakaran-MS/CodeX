namespace CoreX.Vectra.Binding;

using System;
using CoreX.Vectra.Contracts.Requests;

internal sealed class MetadataBinder
{
    private readonly StringComparer _comparer;

    public MetadataBinder(StringComparer comparer)
    {
        _comparer = comparer;
    }

    public bool TryGetValue(RequestMetadata metadata, string key, out object? value, out string? error)
    {
        error = null;
        value = null;
        if (_comparer.Equals(key, "$request-id"))
            value = metadata.RequestId;
        else if (_comparer.Equals(key, "$correlation-id"))
            value = metadata.CorrelationId;
        else if (_comparer.Equals(key, "$source"))
            value = metadata.Source;
        else
        {
            bool found = false;
            foreach (var property in metadata.Properties)
            {
                if (!_comparer.Equals(property.Key, key))
                    continue;
                if (found)
                {
                    error = $"Metadata key '{key}' is ambiguous.";
                    return false;
                }
                found = true;
                value = property.Value;
            }
            return found;
        }
        return value is not null;
    }
}