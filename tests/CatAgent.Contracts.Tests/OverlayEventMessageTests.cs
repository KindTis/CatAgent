using CatAgent.Contracts;

namespace CatAgent.Contracts.Tests;

public class OverlayEventMessageTests
{
    [Fact]
    public void CreateState_AssignsAllFields()
    {
        var now = new DateTimeOffset(2026, 3, 29, 10, 0, 0, TimeSpan.FromHours(9));

        var message = OverlayEventMessage.CreateState(
            OverlayState.Active,
            tokenInTotal: 10,
            tokenOutTotal: 20,
            timestamp: now);

        Assert.Equal(1, message.Version);
        Assert.Equal("state", message.Type);
        Assert.Equal(OverlayState.Active, message.State);
        Assert.Equal(10, message.TokenInTotal);
        Assert.Equal(20, message.TokenOutTotal);
        Assert.Equal(now, message.Timestamp);
    }
}
