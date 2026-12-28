using OBDelevenLogParser.Cli.Helpers;

namespace OBDelevenLogParser.Tests;

public class CliArgumentTests
{
    [Fact]
    public void ParseArgs_NoArguments_LeavesInputNull()
    {
        var result = CliArgumentHelpers.ParseArgs([]);

        Assert.True(result.IsValid);
        Assert.Null(result.InputPath);
        Assert.Null(result.OutputPath);
    }

    [Fact]
    public void ParseArgs_PositionalInput()
    {
        var result = CliArgumentHelpers.ParseArgs(["log.txt"]);

        Assert.Equal("log.txt", result.InputPath);
    }

    [Theory]
    [InlineData("-i")]
    [InlineData("--input")]
    public void ParseArgs_ShortAndLongInput(string option)
    {
        var result = CliArgumentHelpers.ParseArgs([option, "log.txt"]);

        Assert.Equal("log.txt", result.InputPath);
    }

    [Theory]
    [InlineData("-o")]
    [InlineData("--output")]
    public void ParseArgs_ShortAndLongOutput(string option)
    {
        var result = CliArgumentHelpers.ParseArgs(["in.txt", option, "out.json"]);

        Assert.Equal("out.json", result.OutputPath);
    }

    [Fact]
    public void ParseArgs_EqualsForm()
    {
        var result = CliArgumentHelpers.ParseArgs(["--input=in.txt", "--output=out.json"]);

        Assert.Equal("in.txt", result.InputPath);
        Assert.Equal("out.json", result.OutputPath);
    }

    [Theory]
    [InlineData("--input")]
    [InlineData("--output")]
    public void ParseArgs_MissingValue_IsFailure(string option)
    {
        var result = CliArgumentHelpers.ParseArgs([option]);

        Assert.False(result.IsValid);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void ParseArgs_UnknownOption_IsFailure()
    {
        var result = CliArgumentHelpers.ParseArgs(["--nope", "x"]);

        Assert.False(result.IsValid);
        Assert.Contains("--nope", result.Error!);
    }

    [Fact]
    public void ParseArgs_SecondPositional_IsFailure()
    {
        var result = CliArgumentHelpers.ParseArgs(["a.txt", "b.txt"]);

        Assert.False(result.IsValid);
    }
}
