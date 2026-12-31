namespace CoreX.Vectra.Tests.Binding;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CoreX.Vectra.Binding;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;
using CoreX.Vectra.Options;
using Xunit;
using VectraTypeConverter = CoreX.Vectra.Binding.TypeConverter;

public sealed class ParameterBinderTests
{
    [Fact]
    public void Binds_positional_named_metadata_and_defaults()
    {
        var command = Descriptor(
            new CommandParameter { Name = "board-id", ParameterType = typeof(int), IsRequired = true, Position = 0 },
            new CommandParameter { Name = "include-status", ParameterType = typeof(bool), Aliases = new[] { "s" } },
            new CommandParameter { Name = "count", ParameterType = typeof(int), HasDefaultValue = true, DefaultValue = "7" },
            new CommandParameter { Name = "correlation", Source = CommandParameterSource.Metadata, MetadataKey = "$correlation-id", IsRequired = true },
            new CommandParameter { Name = "tenant", Source = CommandParameterSource.Metadata });
        var request = new VectraRequest
        {
            Arguments = new[] { new RequestArgument { Position = 0, Value = "1001" } },
            Parameters = new[] { new RequestParameter { Name = "S", Value = "true" } },
            Metadata = new RequestMetadata
            {
                CorrelationId = "abc",
                Properties = new Dictionary<string, object?> { ["Tenant"] = "north" }
            }
        };

        var result = new ParameterBinder().Bind(request, command);

        Assert.True(result.Success);
        Assert.Equal(1001, result.Value!["board-id"]);
        Assert.Equal(true, result.Value["include-status"]);
        Assert.Equal(7, result.Value["count"]);
        Assert.Equal("abc", result.Value["correlation"]);
        Assert.Equal("north", result.Value["tenant"]);
    }

    [Fact]
    public void Reports_missing_invalid_unknown_and_unresolved_values()
    {
        var command = Descriptor(
            new CommandParameter { Name = "required", IsRequired = true },
            new CommandParameter { Name = "number", ParameterType = typeof(int) });
        var request = new VectraRequest
        {
            Parameters = new[]
            {
                new RequestParameter { Name = "number", Value = "not-a-number" },
                new RequestParameter { Name = "unknown", Value = "x" }
            }
        };

        var result = new ParameterBinder().Bind(request, command);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, error => error.Code == VectraErrorCodes.MissingParameter && error.Target == "required");
        Assert.Contains(result.Errors, error => error.Code == VectraErrorCodes.InvalidParameter && error.Target == "number");
        Assert.Contains(result.Errors, error => error.Target == "unknown");

        var unresolved = new VectraRequest { UnresolvedTokens = new[] { new RequestArgument { Value = "board" } } };
        Assert.Contains(new ParameterBinder().Bind(unresolved, command).Errors,
            error => error.Code == VectraErrorCodes.InvalidRequest);
    }

    [Fact]
    public void Rejects_duplicate_inputs_invalid_defaults_and_ambiguous_metadata()
    {
        var duplicate = Descriptor(new CommandParameter { Name = "x", Position = 0 });
        var request = new VectraRequest
        {
            Parameters = new[] { new RequestParameter { Name = "x", Value = "named" } },
            Arguments = new[] { new RequestArgument { Position = 0, Value = "positional" } }
        };
        Assert.Contains(new ParameterBinder().Bind(request, duplicate).Errors,
            error => error.Target == "x" && error.Code == VectraErrorCodes.InvalidParameter);

        var invalidDefault = Descriptor(new CommandParameter
        {
            Name = "number", ParameterType = typeof(int), HasDefaultValue = true, DefaultValue = null
        });
        Assert.Contains(new ParameterBinder().Bind(new VectraRequest(), invalidDefault).Errors,
            error => error.Target == "number" && error.Code == VectraErrorCodes.InvalidParameter);

        var metadataCommand = Descriptor(new CommandParameter { Name = "tenant", Source = CommandParameterSource.Metadata });
        var ambiguous = new VectraRequest
        {
            Metadata = new RequestMetadata
            {
                Properties = new Dictionary<string, object?> { ["tenant"] = "one", ["TENANT"] = "two" }
            }
        };
        Assert.Contains(new ParameterBinder().Bind(ambiguous, metadataCommand).Errors,
            error => error.Target == "tenant" && error.Code == VectraErrorCodes.InvalidParameter);
    }

    [Theory]
    [InlineData(DuplicateOptionBehavior.Reject, false, null)]
    [InlineData(DuplicateOptionBehavior.FirstWins, true, "one")]
    [InlineData(DuplicateOptionBehavior.LastWins, true, "two")]
    public void Duplicate_policy_applies_across_parameter_aliases(
        DuplicateOptionBehavior behavior, bool success, string? expected)
    {
        var binder = new ParameterBinder(new VectraOptions { DuplicateOptions = behavior });
        var command = Descriptor(new CommandParameter { Name = "name", Aliases = new[] { "n" } });
        var request = new VectraRequest
        {
            Parameters = new[]
            {
                new RequestParameter { Name = "name", Value = "one" },
                new RequestParameter { Name = "n", Value = "two" }
            }
        };

        var result = binder.Bind(request, command);
        Assert.Equal(success, result.Success);
        if (success)
            Assert.Equal(expected, result.Value!["name"]);
        else
            Assert.Contains(result.Errors, error => error.Code == VectraErrorCodes.InvalidParameter);
    }

    [Fact]
    public void Uses_custom_converter_and_rejects_wrong_result_type()
    {
        var command = Descriptor(new CommandParameter { Name = "number", ParameterType = typeof(int) });
        var request = new VectraRequest
        {
            Parameters = new[] { new RequestParameter { Name = "number", Value = "anything" } }
        };
        var valid = new ParameterBinder(converters: new[] { new TestConverter(42) }).Bind(request, command);
        Assert.Equal(42, valid.Value!["number"]);

        var invalid = new ParameterBinder(converters: new[] { new TestConverter("wrong") }).Bind(request, command);
        Assert.False(invalid.Success);
        Assert.Equal(VectraErrorCodes.InvalidParameter, Assert.Single(invalid.Errors).Code);
    }

    [Theory]
    [InlineData("127", typeof(sbyte), (sbyte)127)]
    [InlineData("65535", typeof(ushort), (ushort)65535)]
    [InlineData("-42", typeof(int), -42)]
    [InlineData("3.5", typeof(double), 3.5)]
    [InlineData("true", typeof(bool), true)]
    [InlineData("ready", typeof(BoardStatus), BoardStatus.Ready)]
    public void Converts_supported_scalars(string input, Type type, object expected)
    {
        var converter = new VectraTypeConverter();
        Assert.True(converter.TryConvert(input, type, out object? value, out string? error), error);
        Assert.Equal(expected, value);
    }

    [Fact]
    public void Converts_nullable_and_json_values_with_invariant_culture()
    {
        var converter = new VectraTypeConverter();
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            using var json = JsonDocument.Parse("12.5");
            Assert.True(converter.TryConvert(json.RootElement, typeof(decimal), out var value, out _));
            Assert.Equal(12.5m, value);
            Assert.True(converter.TryConvert(null, typeof(int?), out value, out _));
            Assert.Null(value);
            Assert.False(converter.TryConvert(1.5, typeof(int), out _, out _));
            Assert.False(converter.TryConvert("256", typeof(byte), out _, out _));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public async Task Shared_binder_handles_concurrent_requests()
    {
        var binder = new ParameterBinder();
        var command = Descriptor(new CommandParameter { Name = "id", ParameterType = typeof(int), IsRequired = true });
        var tasks = Enumerable.Range(0, 40).Select(id => Task.Run(() =>
        {
            var request = new VectraRequest
            {
                Parameters = new[] { new RequestParameter { Name = "id", Value = id.ToString(CultureInfo.InvariantCulture) } }
            };
            return (Expected: id, Result: binder.Bind(request, command));
        }));

        foreach (var item in await Task.WhenAll(tasks))
        {
            Assert.True(item.Result.Success);
            Assert.Equal(item.Expected, item.Result.Value!["id"]);
        }
    }

    private static CommandDescriptor Descriptor(params CommandParameter[] parameters) =>
        new CommandDescriptor { Signature = new CommandSignature { Path = new[] { "run" }, Parameters = parameters } };

    public enum BoardStatus { Ready }

    private sealed class TestConverter : IParameterValueConverter
    {
        private readonly object _value;

        public TestConverter(object value) => _value = value;
        public bool CanConvert(Type targetType) => targetType == typeof(int);
        public bool TryConvert(object? value, Type targetType, out object? converted, out string? error)
        {
            converted = _value;
            error = null;
            return true;
        }
    }
}
