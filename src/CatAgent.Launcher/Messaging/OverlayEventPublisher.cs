using CatAgent.Contracts;
using CatAgent.Launcher.State;

namespace CatAgent.Launcher.Messaging;

public sealed class OverlayEventPublisher
{
    private readonly OverlayPipeServer _pipeServer;

    public OverlayEventPublisher(OverlayPipeServer pipeServer)
    {
        _pipeServer = pipeServer;
    }

    public Task PublishStateAsync(
        AgentState state,
        int tokenInTotal,
        int tokenOutTotal,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken = default)
    {
        var payload = OverlayEventMessage.CreateState(
            ToOverlayState(state),
            tokenInTotal,
            tokenOutTotal,
            timestamp);

        return _pipeServer.PublishAsync(payload, cancellationToken);
    }

    public Task PublishAsync(OverlayEventMessage payload, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return _pipeServer.PublishAsync(payload, cancellationToken);
    }

    private static OverlayState ToOverlayState(AgentState state)
    {
        return state switch
        {
            AgentState.Disconnected => OverlayState.Disconnect,
            AgentState.Idle => OverlayState.Idle,
            AgentState.Working => OverlayState.Active,
            _ => OverlayState.Disconnect,
        };
    }
}
