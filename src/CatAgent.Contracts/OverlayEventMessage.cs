namespace CatAgent.Contracts;

public sealed record OverlayEventMessage(
    int Version,
    string Type,
    OverlayState State,
    int TokenInTotal,
    int TokenOutTotal,
    DateTimeOffset Timestamp)
{
    public static OverlayEventMessage CreateState(
        OverlayState state,
        int tokenInTotal,
        int tokenOutTotal,
        DateTimeOffset timestamp)
    {
        return new OverlayEventMessage(
            Version: 1,
            Type: "state",
            State: state,
            TokenInTotal: tokenInTotal,
            TokenOutTotal: tokenOutTotal,
            Timestamp: timestamp);
    }
}
