using System.Reflection;

namespace CatAgent.Launcher.Tests;

public class AnsiStripperTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Strip_NullOrEmpty_ReturnsEmptyString(string? value)
    {
        var result = Strip(value);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void Strip_RemovesAnsiEscapeSequences()
    {
        var result = Strip("\u001b[31mred\u001b[0m plain");

        Assert.Equal("red plain", result);
    }

    private static string Strip(string? value)
    {
        var type = Type.GetType("CatAgent.Launcher.Parsing.AnsiStripper, CatAgent.Launcher", throwOnError: true)!;
        var method = type.GetMethod("Strip", BindingFlags.Public | BindingFlags.Static)!;
        return (string)method.Invoke(null, new object?[] { value })!;
    }
}
