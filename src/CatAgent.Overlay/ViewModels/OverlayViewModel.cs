using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CatAgent.Overlay.ViewModels;

public sealed class OverlayViewModel : INotifyPropertyChanged
{
    private bool _isConnected;
    private long _inputTokens;
    private long _outputTokens;
    private bool _isOverlayTextVisible = true;

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsConnected
    {
        get => _isConnected;
        set
        {
            if (_isConnected == value)
            {
                return;
            }

            _isConnected = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(OverlayText));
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

    public string StatusText => IsConnected ? "Connected" : "Disconnected";

    public string OverlayText => IsOverlayTextVisible
        ? $"IN: {InputTokens}  OUT: {OutputTokens}"
        : string.Empty;

    public void ToggleOverlayText()
    {
        IsOverlayTextVisible = !IsOverlayTextVisible;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
