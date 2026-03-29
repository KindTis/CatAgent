using CatAgent.Contracts;
using CatAgent.Overlay.Animation;
using CatAgent.Overlay.Assets;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;

namespace CatAgent.Overlay.ViewModels;

public sealed class OverlayViewModel : INotifyPropertyChanged
{
    private const int ActiveLoopBurstRepeatCount = 3;
    private readonly AnimationQueue _animationQueue;
    private readonly Queue<string> _pendingFrames = new();

    private OverlayState _state = OverlayState.Disconnect;
    private long _inputTokens;
    private long _outputTokens;
    private bool _isOverlayTextVisible = true;
    private long? _previousInputTokens;
    private long? _previousOutputTokens;
    private string _currentSpriteKey = SpriteSet.Disconnect;
    private string _spriteDirectory = SpriteAssetLocator.Resolve(AppContext.BaseDirectory, Environment.CurrentDirectory);

    public OverlayViewModel(AnimationSettings? animationSettings = null)
    {
        _animationQueue = new AnimationQueue(animationSettings);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsConnected
    {
        get => _state != OverlayState.Disconnect;
        set
        {
            var targetState = value
                ? (_state == OverlayState.Disconnect ? OverlayState.Idle : _state)
                : OverlayState.Disconnect;
            SetState(targetState);
        }
    }

    public long InputTokens
    {
        get => _inputTokens;
        set
        {
            if (_inputTokens == value)
            {
                return;
            }

            _inputTokens = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(OverlayText));
        }
    }

    public long OutputTokens
    {
        get => _outputTokens;
        set
        {
            if (_outputTokens == value)
            {
                return;
            }

            _outputTokens = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(OverlayText));
        }
    }

    public bool IsOverlayTextVisible
    {
        get => _isOverlayTextVisible;
        private set
        {
            if (_isOverlayTextVisible == value)
            {
                return;
            }

            _isOverlayTextVisible = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(OverlayText));
        }
    }

    public OverlayState State => _state;

    public string StatusText => _state switch
    {
        OverlayState.Active => "작업중",
        OverlayState.Idle => "대기",
        _ => "미연결",
    };

    public string OverlayText => IsOverlayTextVisible
        ? $"IN: {InputTokens}  OUT: {OutputTokens}"
        : string.Empty;

    public TimeSpan FrameInterval => _animationQueue.Settings.FrameInterval;

    public string CurrentSpriteKey
    {
        get => _currentSpriteKey;
        private set
        {
            if (string.Equals(_currentSpriteKey, value, StringComparison.Ordinal))
            {
                return;
            }

            _currentSpriteKey = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentSpritePath));
        }
    }

    public string CurrentSpritePath => Path.Combine(_spriteDirectory, $"{CurrentSpriteKey}.png");

    public string SpriteDirectory
    {
        get => _spriteDirectory;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);

            if (string.Equals(_spriteDirectory, value, StringComparison.Ordinal))
            {
                return;
            }

            _spriteDirectory = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentSpritePath));
        }
    }

    public void ToggleOverlayText()
    {
        IsOverlayTextVisible = !IsOverlayTextVisible;
    }

    public void ApplyEvent(OverlayEventMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        ApplyEvent(message.TokenInTotal, message.TokenOutTotal, message.State);
    }

    public void ApplyEvent(long inputTokens, long outputTokens, OverlayState state)
    {
        if (_state == OverlayState.Active && state != OverlayState.Active)
        {
            _pendingFrames.Clear();
        }

        var previousIn = _previousInputTokens ?? inputTokens;
        var previousOut = _previousOutputTokens ?? outputTokens;

        _animationQueue.EnqueueForDelta(
            previousIn,
            previousOut,
            inputTokens,
            outputTokens,
            isConnected: state != OverlayState.Disconnect);

        foreach (var frame in _animationQueue.DequeueAll())
        {
            _pendingFrames.Enqueue(frame);
        }

        _previousInputTokens = inputTokens;
        _previousOutputTokens = outputTokens;

        InputTokens = inputTokens;
        OutputTokens = outputTokens;
        SetState(state);

        // Start rendering immediately when a new burst is queued.
        if (_pendingFrames.Count > 0)
        {
            AdvanceAnimationFrame();
        }
    }

    public void AdvanceAnimationFrame()
    {
        if (_pendingFrames.Count == 0 && _state == OverlayState.Active)
        {
            EnqueueActiveLoopFrames();
        }

        if (_pendingFrames.TryDequeue(out var frame))
        {
            CurrentSpriteKey = frame;
            return;
        }

        CurrentSpriteKey = _state == OverlayState.Disconnect ? SpriteSet.Disconnect : SpriteSet.Idle;
    }

    public string PeekNextAnimationKind()
    {
        if (_pendingFrames.TryPeek(out var pending))
        {
            return ToAnimationKind(pending);
        }

        return ToAnimationKind(CurrentSpriteKey);
    }

    private void EnqueueActiveLoopFrames()
    {
        EnqueueBurstFrames(SpriteSet.In0, SpriteSet.In1, ActiveLoopBurstRepeatCount);
        EnqueueBurstFrames(SpriteSet.Out0, SpriteSet.Out1, ActiveLoopBurstRepeatCount);
    }

    private void EnqueueBurstFrames(string firstFrame, string secondFrame, int repeatCount)
    {
        for (var repeat = 0; repeat < repeatCount; repeat++)
        {
            for (var index = 0; index < _animationQueue.Settings.BurstFrameCount; index++)
            {
                _pendingFrames.Enqueue(index % 2 == 0 ? firstFrame : secondFrame);
            }
        }
    }

    private void SetState(OverlayState state)
    {
        if (_state == state)
        {
            return;
        }

        _state = state;
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(IsConnected));
        OnPropertyChanged(nameof(StatusText));
    }

    private static string ToAnimationKind(string spriteKey)
    {
        if (spriteKey.StartsWith("in_", StringComparison.Ordinal))
        {
            return "in";
        }

        if (spriteKey.StartsWith("out_", StringComparison.Ordinal))
        {
            return "out";
        }

        return spriteKey;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
