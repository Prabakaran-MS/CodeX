namespace CoreX.Vectra.Binding;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;
using CoreX.Vectra.Options;

/// <summary>Binds named, positional, and explicitly configured metadata values.</summary>
public sealed class ParameterBinder : IParameterBinder
{
    private readonly StringComparer _comparer;
    private readonly DuplicateOptionBehavior _duplicates;
    private readonly IParameterValueConverter[] _converters;
    private readonly TypeConverter _defaultConverter = new TypeConverter();
    private readonly MetadataBinder _metadataBinder;

    /// <summary>Creates a binder with optional matching settings and custom converters.</summary>
    /// <remarks>Custom converters are considered in the order supplied before the built-in converter.</remarks>
    public ParameterBinder(VectraOptions? options = null, IEnumerable<IParameterValueConverter>? converters = null)
    {
        options ??= new VectraOptions();
        if (!Enum.IsDefined(typeof(DuplicateOptionBehavior), options.DuplicateOptions))
            throw new ArgumentOutOfRangeException(nameof(options), "Invalid duplicate option behavior.");
        _comparer = options.CaseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
        _duplicates = options.DuplicateOptions;
        _converters = converters?.ToArray() ?? Array.Empty<IParameterValueConverter>();
        if (_converters.Any(converter => converter is null))
            throw new ArgumentException("Converters cannot contain null entries.", nameof(converters));
        _metadataBinder = new MetadataBinder(_comparer);
    }

    /// <inheritdoc />
    public VectraOperationResult<IReadOnlyDictionary<string, object?>> Bind(
        VectraRequest request,
        CommandDescriptor command)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(command);

        var errors = new List<VectraError>();
        if (request.UnresolvedTokens.Count != 0)
            errors.Add(Error(VectraErrorCodes.InvalidRequest, "Command tokens must be resolved before binding."));
        RequestMetadata? metadata = request.Metadata;
        if (metadata is null)
            return VectraOperationResult<IReadOnlyDictionary<string, object?>>.Failed(
                new[] { Error(VectraErrorCodes.InvalidRequest, "Request metadata is required.") });
        if (command.Signature is null)
            return VectraOperationResult<IReadOnlyDictionary<string, object?>>.Failed(
                new[] { Error(VectraErrorCodes.InvalidSignature, "A command signature is required.") });

        var names = new HashSet<string>(_comparer);
        var named = new Dictionary<string, CommandParameter>(_comparer);
        var positional = new Dictionary<int, CommandParameter>();
        foreach (CommandParameter parameter in command.Signature.Parameters)
        {
            if (parameter is null || string.IsNullOrWhiteSpace(parameter.Name) ||
                parameter.ParameterType is null)
            {
                errors.Add(Error(VectraErrorCodes.InvalidSignature, "A parameter has an invalid name or type."));
                continue;
            }

            if (!names.Add(parameter.Name))
                errors.Add(Error(VectraErrorCodes.InvalidSignature, "Parameter names must be unique.", parameter.Name));
            if (!Enum.IsDefined(typeof(CommandParameterSource), parameter.Source) ||
                (parameter.IsRequired && parameter.HasDefaultValue))
                errors.Add(Error(VectraErrorCodes.InvalidSignature, "The parameter has invalid source or default settings.", parameter.Name));

            if (parameter.Source == CommandParameterSource.Metadata)
            {
                if (parameter.Position is not null || parameter.Aliases.Count != 0 ||
                    (parameter.MetadataKey is not null && string.IsNullOrWhiteSpace(parameter.MetadataKey)))
                    errors.Add(Error(VectraErrorCodes.InvalidSignature, "The metadata parameter has invalid settings.", parameter.Name));
                continue;
            }

            if (parameter.MetadataKey is not null)
                errors.Add(Error(VectraErrorCodes.InvalidSignature, "Only metadata parameters can specify a metadata key.", parameter.Name));
            AddName(named, parameter.Name, parameter, errors);
            foreach (string alias in parameter.Aliases)
                AddName(named, alias, parameter, errors);
            if (parameter.Position is int position &&
                (position < 0 || !positional.TryAdd(position, parameter)))
                errors.Add(Error(VectraErrorCodes.InvalidSignature, "Parameter positions must be unique and non-negative.", parameter.Name));
        }

        if (errors.Count != 0)
            return VectraOperationResult<IReadOnlyDictionary<string, object?>>.Failed(errors);

        var supplied = new Dictionary<string, object?>(_comparer);
        foreach (RequestParameter item in request.Parameters)
        {
            if (item is null || string.IsNullOrWhiteSpace(item.Name) || !named.TryGetValue(item.Name, out var parameter))
            {
                errors.Add(Error(VectraErrorCodes.InvalidParameter, "Unknown or invalid named parameter.", item?.Name));
                continue;
            }

            if (supplied.ContainsKey(parameter.Name))
            {
                if (_duplicates == DuplicateOptionBehavior.Reject)
                    errors.Add(Error(VectraErrorCodes.InvalidParameter, "Parameter was supplied more than once.", parameter.Name));
                else if (_duplicates == DuplicateOptionBehavior.LastWins)
                    supplied[parameter.Name] = item.Value;
            }
            else
                supplied.Add(parameter.Name, item.Value);
        }

        foreach (RequestArgument item in request.Arguments)
        {
            if (item is null || !positional.TryGetValue(item.Position, out var parameter))
            {
                errors.Add(Error(VectraErrorCodes.InvalidParameter, "Unexpected positional argument."));
                continue;
            }
            if (!supplied.TryAdd(parameter.Name, item.Value))
                errors.Add(Error(VectraErrorCodes.InvalidParameter, "Parameter was supplied by more than one source.", parameter.Name));
        }

        var bound = new Dictionary<string, object?>(_comparer);
        foreach (CommandParameter parameter in command.Signature.Parameters)
        {
            bool found = supplied.TryGetValue(parameter.Name, out object? value);
            if (parameter.Source == CommandParameterSource.Metadata)
            {
                found = _metadataBinder.TryGetValue(
                    metadata, parameter.MetadataKey ?? parameter.Name, out value, out string? error);
                if (error is not null)
                {
                    errors.Add(Error(VectraErrorCodes.InvalidParameter, error, parameter.Name));
                    continue;
                }
            }

            if (!found)
            {
                if (parameter.HasDefaultValue)
                    value = parameter.DefaultValue;
                else
                {
                    if (parameter.IsRequired)
                        errors.Add(Error(VectraErrorCodes.MissingParameter, "A required parameter is missing.", parameter.Name));
                    continue;
                }
            }

            if (!TryConvert(value, parameter.ParameterType, out object? converted, out string? conversionError))
                errors.Add(Error(VectraErrorCodes.InvalidParameter, conversionError ?? "Parameter conversion failed.", parameter.Name));
            else
                bound.Add(parameter.Name, converted);
        }

        return errors.Count == 0
            ? VectraOperationResult<IReadOnlyDictionary<string, object?>>.Succeeded(
                new ReadOnlyDictionary<string, object?>(bound))
            : VectraOperationResult<IReadOnlyDictionary<string, object?>>.Failed(errors);
    }

    private static void AddName(
        Dictionary<string, CommandParameter> names,
        string name,
        CommandParameter parameter,
        List<VectraError> errors)
    {
        if (string.IsNullOrWhiteSpace(name) || !names.TryAdd(name, parameter))
            errors.Add(Error(VectraErrorCodes.InvalidSignature, "Parameter names and aliases must be unique and nonempty.", parameter.Name));
    }

    private bool TryConvert(object? value, Type targetType, out object? converted, out string? error)
    {
        foreach (IParameterValueConverter converter in _converters)
        {
            if (converter.CanConvert(targetType))
            {
                if (!converter.TryConvert(value, targetType, out converted, out error))
                    return false;
                return ValidateConverted(converted, targetType, out error);
            }
        }

        if (_defaultConverter.CanConvert(targetType))
            return _defaultConverter.TryConvert(value, targetType, out converted, out error);

        converted = value;
        return ValidateConverted(converted, targetType, out error);
    }

    private static bool ValidateConverted(object? value, Type targetType, out string? error)
    {
        Type type = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if ((value is null && (!targetType.IsValueType || type != targetType)) ||
            (value is not null && type.IsInstanceOfType(value)))
        {
            error = null;
            return true;
        }
        error = $"The supplied value is not compatible with '{targetType.Name}'.";
        return false;
    }

    private static VectraError Error(string code, string message, string? target = null) =>
        new VectraError { Code = code, Message = message, Target = target };
}