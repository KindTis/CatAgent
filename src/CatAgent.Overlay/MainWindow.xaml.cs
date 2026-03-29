using CatAgent.Contracts;
using CatAgent.Overlay.Messaging;
using CatAgent.Overlay.ViewModels;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace CatAgent.Overlay;

public partial class MainWindow : Window
{
    private const string OverlayPipeName = "catagent-overlay-v1";

    private readonly OverlayViewModel _viewModel;
    private readonly OverlayPipeClient _pipeClient;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly DispatcherTimer _animationTimer;
    private Task? _pipeTask;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new OverlayViewModel();
        DataContext = _viewModel;

        _pipeClient = new OverlayPipeClient(OverlayPipeName);
        _animationTimer = new DispatcherTimer
        {
            Interval = _viewModel.FrameInterval,
        };
        _animationTimer.Tick += AnimationTimer_Tick;

        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _animationTimer.Start();
        _pipeTask = _pipeClient.RunAsync(
            onMessage: message => Dispatcher.Invoke(() => _viewModel.ApplyEvent(message)),
            onConnectionChanged: connected => Dispatcher.Invoke(() =>
            {
                if (connected && _viewModel.State == OverlayState.Disconnect)
                {
                    _viewModel.ApplyEvent(_viewModel.InputTokens, _viewModel.OutputTokens, OverlayState.Idle);
                }

                if (!connected)
                {
                    _viewModel.ApplyEvent(_viewModel.InputTokens, _viewModel.OutputTokens, OverlayState.Disconnect);
                }
            }),
            cancellationToken: _lifetime.Token);
    }

    private async void MainWindow_Closed(object? sender, EventArgs e)
    {
        _animationTimer.Stop();
        _lifetime.Cancel();

        if (_pipeTask is not null)
        {
            try
            {
                await _pipeTask;
            }
            catch (OperationCanceledException)
            {
            }
        }

        _lifetime.Dispose();
    }

    private void AnimationTimer_Tick(object? sender, EventArgs e)
    {
        _viewModel.AdvanceAnimationFrame();
    }

    private void MenuButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { ContextMenu: not null } element)
        {
            element.ContextMenu.PlacementTarget = element;
            element.ContextMenu.IsOpen = true;
        }
    }

    private void ToggleOverlayTextMenu_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.ToggleOverlayText();
    }

    private void ExitMenu_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source &&
            IsDescendantOf(source, MenuButton))
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
        }
    }

    private static bool IsDescendantOf(DependencyObject source, DependencyObject ancestor)
    {
        for (DependencyObject? current = source; current is not null; current = GetParent(current))
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    private static DependencyObject? GetParent(DependencyObject element)
    {
        return element switch
        {
            Visual => VisualTreeHelper.GetParent(element),
            Visual3D => VisualTreeHelper.GetParent(element),
            FrameworkContentElement content => content.Parent,
            _ => LogicalTreeHelper.GetParent(element),
        };
    }
}
