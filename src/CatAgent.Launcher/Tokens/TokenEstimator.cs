namespace CatAgent.Launcher.Tokens;

public sealed class TokenEstimator
{
    public int InputTotal { get; private set; }

    public int OutputTotal { get; private set; }

    public int AddInput(string? value)
    {
        var delta = Estimate(value);
        InputTotal += delta;
        return delta;
    }

    public int AddOutput(string? value)
    {
        var delta = Estimate(value);
        OutputTotal += delta;
        return delta;
    }

    private static int Estimate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return 0;
        }

        return Math.Max(1, (value.Length + 3) / 4);
    }
}
