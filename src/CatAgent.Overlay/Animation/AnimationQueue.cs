using System.Collections.Generic;

namespace CatAgent.Overlay.Animation;

public sealed class AnimationQueue
{
    private readonly Queue<string> _pending = new();

    public AnimationQueue(AnimationSettings? settings = null)
    {
        Settings = settings ?? new AnimationSettings();
    }

    public AnimationSettings Settings { get; }

    public void EnqueueForDelta(long previousIn, long previousOut, long currentIn, long currentOut, bool isConnected)
    {
        if (!isConnected)
        {
            Enqueue(SpriteSet.Disconnect);
            return;
        }

        var inIncreased = currentIn > previousIn;
        var outIncreased = currentOut > previousOut;

        if (inIncreased)
        {
            EnqueueBurst(SpriteSet.In0, SpriteSet.In1);
        }

        if (outIncreased)
        {
            EnqueueBurst(SpriteSet.Out0, SpriteSet.Out1);
        }

        if (!inIncreased && !outIncreased)
        {
            Enqueue(SpriteSet.Idle);
        }
    }

    public IReadOnlyList<string> DequeueAll()
    {
        var frames = new List<string>(_pending.Count);
        while (_pending.TryDequeue(out var frame))
        {
            frames.Add(frame);
        }

        return frames;
    }

    private void EnqueueBurst(string first, string second)
    {
        for (var index = 0; index < Settings.BurstFrameCount; index++)
        {
            Enqueue(index % 2 == 0 ? first : second);
        }
    }

    private void Enqueue(string assetKey)
    {
        if (!SpriteSet.IsKnownAsset(assetKey))
        {
            throw new ArgumentException($"Unknown sprite asset key: {assetKey}", nameof(assetKey));
        }

        _pending.Enqueue(assetKey);
    }
}
