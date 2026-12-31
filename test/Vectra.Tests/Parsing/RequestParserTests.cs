namespace CoreX.Vectra.Tests.Parsing;

using System;
using System.Collections.Generic;
using System.Linq;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;
using CoreX.Vectra.Options;
using CoreX.Vectra.Parsing;
using Xunit;

public sealed class RequestParserTests
{
    [Fact]
    public void Parses_quoted_values_options_and_unresolved_tokens()
    {
        var metadata = new RequestMetadata { CorrelationId = "correlation" };
        var request = new VectraRequest
        {
            RawText = "device board get --board-id 1001 --name=\"a b\" --path 'x\\'y' -- -42",
            Metadata = metadata,
            Payload = "payload"
        };

        var result = new RequestParser().Parse(request);

        Assert.True(result.Success);
        VectraRequest parsed = Assert.IsType<VectraRequest>(result.Value);
        Assert.Equal("device", parsed.Command);
        Assert.Equal(new object?[] { "board", "get" }, parsed.UnresolvedTokens.Select(item => item.Value));
        Assert.Equal(new[] { "board-id", "name", "path" }, parsed.Parameters.Select(item => item.Name));
        Assert.Equal(new object?[] { "1001", "a b", "x'y" }, parsed.Parameters.Select(item => item.Value));
        Assert.Equal("-42", Assert.Single(parsed.Arguments).Value);
        Assert.Equal(2, parsed.Arguments[0].Position);
        Assert.Same(metadata, parsed.Metadata);
        Assert.Equal("payload", parsed.Payload);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("device 'unterminated")]
    [InlineData("device trailing\\")]
    [InlineData("device --name")]
    [InlineData("device --name --other value")]
    [InlineData("device -z value")]
    [InlineData("device --x 1 --x 2")]
    public void Rejects_malformed_requests(string text)
    {
        var result = new RequestParser().Parse(new VectraRequest { RawText = text });
        Assert.False(result.Success);
        Assert.Equal(VectraErrorCodes.ParseError, Assert.Single(result.Errors).Code);
    }

    [Theory]
    [InlineData(DuplicateOptionBehavior.FirstWins, "first")]
    [InlineData(DuplicateOptionBehavior.LastWins, "second")]
    public void Applies_short_aliases_and_duplicate_policy(DuplicateOptionBehavior policy, string expected)
    {
        var options = new VectraOptions { DuplicateOptions = policy };
        options.ShortOptions.Add("n", "name");
        var parser = new RequestParser(options);
        options.ShortOptions["n"] = "changed";

        var result = parser.Parse(new VectraRequest { RawText = "run -n first --NAME=second" });

        Assert.True(result.Success);
        var parameter = Assert.Single(result.Value!.Parameters);
        Assert.Equal("name", parameter.Name, ignoreCase: true);
        Assert.Equal(expected, parameter.Value);
    }

    [Fact]
    public void Supports_quoted_option_values_and_negative_numbers()
    {
        var result = new RequestParser().Parse(new VectraRequest
        {
            RawText = "run --pattern \"--not-an-option\" --count -42 --empty=''"
        });

        Assert.True(result.Success);
        Assert.Equal(new object?[] { "--not-an-option", "-42", "" }, result.Value!.Parameters.Select(item => item.Value));
    }

    [Fact]
    public void Accepts_structured_requests_and_rejects_mixed_inputs()
    {
        var parser = new RequestParser();
        var structured = new VectraRequest
        {
            Command = "device",
            Subcommands = new[] { "board", "get" },
            Parameters = new[] { new RequestParameter { Name = "board-id", Value = 1001 } }
        };
        Assert.Same(structured, parser.Parse(structured).Value);

        var mixed = parser.Parse(new VectraRequest { RawText = "device", Command = "other" });
        Assert.Equal(VectraErrorCodes.InvalidRequest, Assert.Single(mixed.Errors).Code);
        Assert.Equal(VectraErrorCodes.InvalidRequest, Assert.Single(parser.Parse(new VectraRequest()).Errors).Code);
    }
}
