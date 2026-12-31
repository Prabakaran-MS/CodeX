using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Validation;
using Xunit;

namespace Vectra.Tests.Validation;

public sealed class OptionValidatorTests
{
    [Fact]
    public void Validate_AcceptsStringTypeNameAndSupportedFlags()
    {
        var option = new OptionDescriptorAttribute(
            "opt1",
            nameof(System.String),
            "Option 1",
            BehaviorFlags.Required | BehaviorFlags.AllowEmpty);

        var errors = new OptionValidator().Validate(new[] { option });

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_AcceptsTypeBasedDescriptor()
    {
        var option = new OptionDescriptorAttribute("opt1", typeof(string), "Option 1");

        var errors = new OptionValidator().Validate(new[] { option });

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_ReportsDuplicateNamesUnknownTypesAndUnsupportedFlags()
    {
        var options = new[]
        {
            new OptionDescriptorAttribute("opt1", "String", "First option"),
            new OptionDescriptorAttribute("OPT1", "Missing.Type", "Duplicate option", (BehaviorFlags)8)
        };

        var errors = new OptionValidator().Validate(options);

        Assert.Equal(3, errors.Count);
        Assert.Contains(errors, error => error.Message.Contains("unique", System.StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Message.Contains("not a resolvable CLR type", System.StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Message.Contains("unsupported behavior flags", System.StringComparison.Ordinal));
    }
}
