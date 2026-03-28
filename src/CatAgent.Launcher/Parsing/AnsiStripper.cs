using System.Text.RegularExpressions;

namespace CatAgent.Launcher.Parsing;

public static class AnsiStripper
{
    private static readonly Regex EscapeSequenceRegex = new(
        @"\x1B\[[0-?]*[ -/]*[@-~]|\x1B[@-Z\\-_]|\x1B\][^\a]*(?:\a|\x1B\\)",
        RegexOptions.Compiled);

    public static string Strip(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return EscapeSequenceRegex.Replace(value, string.Empty);
    }
}
