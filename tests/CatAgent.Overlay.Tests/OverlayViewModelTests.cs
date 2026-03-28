using CatAgent.Contracts;
using CatAgent.Overlay.ViewModels;

namespace CatAgent.Overlay.Tests;

public class OverlayViewModelTests
{
    [Fact]
    public void ToggleOverlayText_TogglesVisibility()
    {
        var vm = new OverlayViewModel();
        var before = vm.IsOverlayTextVisible;

        vm.ToggleOverlayText();

        Assert.NotEqual(before, vm.IsOverlayTextVisible);
    }

    [Fact]
    public void ViewModel_ExposesStateAndTokenValues()
    {
        var vm = new OverlayViewModel
        {
            IsConnected = true,
            InputTokens = 12,
            OutputTokens = 34
        };

        Assert.True(vm.IsConnected);
        Assert.Equal(12, vm.InputTokens);
        Assert.Equal(34, vm.OutputTokens);
        Assert.Contains("12", vm.OverlayText);
        Assert.Contains("34", vm.OverlayText);
    }

    [Fact]
    public void ApplyEvent_WhenTokenOutIncreases_QueuesOutAnimation()
    {
        var vm = new OverlayViewModel();
        vm.ApplyEvent(10, 10, OverlayState.Idle);

        vm.ApplyEvent(10, 20, OverlayState.Idle);

        Assert.Equal("out", vm.PeekNextAnimationKind());
    }
}
