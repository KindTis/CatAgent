using CatAgent.Overlay.ViewModels;
using System.Windows;

namespace CatAgent.Overlay;

public partial class MainWindow : Window
{
    private readonly OverlayViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new OverlayViewModel();
        DataContext = _viewModel;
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
}
