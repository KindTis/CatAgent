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

    [Fact]
    public void Active상태에서는_in세번_out세번_루프를_계속재생한다()
    {
        var vm = new OverlayViewModel();
        vm.ApplyEvent(0, 0, OverlayState.Active);

        var kinds = new List<string>();
        for (var index = 0; index < 24; index++)
        {
            vm.AdvanceAnimationFrame();
            kinds.Add(ToAnimationKind(vm.CurrentSpriteKey));
        }

        Assert.All(kinds.Take(12), kind => Assert.Equal("in", kind));
        Assert.All(kinds.Skip(12).Take(12), kind => Assert.Equal("out", kind));
    }

    [Fact]
    public void Active에서_Idle로_바뀌면_루프가_중단된다()
    {
        var vm = new OverlayViewModel();
        vm.ApplyEvent(0, 0, OverlayState.Active);
        vm.AdvanceAnimationFrame();

        vm.ApplyEvent(0, 0, OverlayState.Idle);
        vm.AdvanceAnimationFrame();
        vm.AdvanceAnimationFrame();

        Assert.Equal("idle", vm.PeekNextAnimationKind());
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
}
