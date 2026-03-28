namespace CatAgent.Overlay.Tests;

using CatAgent.Overlay.ViewModels;

public class OverlayViewModelTests
{
    [Fact]
    public void ToggleOverlayText_토글된다()
    {
        var vm = new OverlayViewModel();
        var before = vm.IsOverlayTextVisible;

        vm.ToggleOverlayText();

        Assert.NotEqual(before, vm.IsOverlayTextVisible);
    }

    [Fact]
    public void 상태와_토큰_속성을_보유한다()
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
}
