namespace CatAgent.Overlay.Tests;

using CatAgent.Overlay.Animation;

public class AnimationQueueTests
{
    [Fact]
    public void 기본_프레임_간격은_0_3초다()
    {
        var queue = new AnimationQueue();

        Assert.Equal(TimeSpan.FromSeconds(0.3), queue.Settings.FrameInterval);
    }

    [Fact]
    public void in_증가시_in_burst_1초를_큐잉한다()
    {
        var queue = new AnimationQueue();

        queue.EnqueueForDelta(previousIn: 0, previousOut: 0, currentIn: 5, currentOut: 0, isConnected: true);

        Assert.Equal(new[] { "in_0", "in_1", "in_0", "in_1" }, queue.DequeueAll());
    }

    [Fact]
    public void out_증가시_out_burst_1초를_큐잉한다()
    {
        var queue = new AnimationQueue();

        queue.EnqueueForDelta(previousIn: 0, previousOut: 0, currentIn: 0, currentOut: 9, isConnected: true);

        Assert.Equal(new[] { "out_0", "out_1", "out_0", "out_1" }, queue.DequeueAll());
    }

    [Fact]
    public void in_out_동시_증가시_in_다음_out_순서로_큐잉한다()
    {
        var queue = new AnimationQueue();

        queue.EnqueueForDelta(previousIn: 0, previousOut: 0, currentIn: 4, currentOut: 7, isConnected: true);

        Assert.Equal(new[]
        {
            "in_0", "in_1", "in_0", "in_1",
            "out_0", "out_1", "out_0", "out_1"
        }, queue.DequeueAll());
    }

    [Fact]
    public void 변경없으면_idle을_큐잉한다()
    {
        var queue = new AnimationQueue();

        queue.EnqueueForDelta(previousIn: 10, previousOut: 20, currentIn: 10, currentOut: 20, isConnected: true);

        Assert.Equal(new[] { "idle" }, queue.DequeueAll());
    }

    [Fact]
    public void 연결끊김이면_disconnect를_큐잉한다()
    {
        var queue = new AnimationQueue();

        queue.EnqueueForDelta(previousIn: 1, previousOut: 1, currentIn: 2, currentOut: 2, isConnected: false);

        Assert.Equal(new[] { "disconnect" }, queue.DequeueAll());
    }
}
