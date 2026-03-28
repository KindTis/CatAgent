namespace CatAgent.Overlay.Animation;

public sealed class AnimationSettings
{
    public static readonly TimeSpan DefaultFrameInterval = TimeSpan.FromSeconds(0.3);
    public static readonly TimeSpan DefaultBurstDuration = TimeSpan.FromSeconds(1);

    public AnimationSettings(TimeSpan? frameInterval = null, TimeSpan? burstDuration = null)
    {
        FrameInterval = frameInterval ?? DefaultFrameInterval;
        BurstDuration = burstDuration ?? DefaultBurstDuration;

        if (FrameInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(frameInterval), "FrameInterval must be positive.");
        }

        if (BurstDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(burstDuration), "BurstDuration must be positive.");
        }
    }

    public TimeSpan FrameInterval { get; }

    public TimeSpan BurstDuration { get; }

    public int BurstFrameCount => Math.Max(1, (int)Math.Ceiling(BurstDuration.TotalSeconds / FrameInterval.TotalSeconds));
}
