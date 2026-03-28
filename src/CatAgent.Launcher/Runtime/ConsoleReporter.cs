using CatAgent.Launcher.State;

namespace CatAgent.Launcher.Runtime;

public sealed class ConsoleReporter
{
    private readonly TextWriter _writer;

    public ConsoleReporter(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        _writer = writer;
    }

    public void ReportState(AgentState state)
    {
        _writer.WriteLine($"[catagent] state: {state.ToString().ToLowerInvariant()}");
    }

    public void ReportTotals(int inputTotal, int outputTotal)
    {
        _writer.WriteLine($"[catagent] totals: input={inputTotal} output={outputTotal}");
    }
}
