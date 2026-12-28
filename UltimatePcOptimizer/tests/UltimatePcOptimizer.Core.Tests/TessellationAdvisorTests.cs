using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class TessellationAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Over_tessellating_app_controlled_caps_in_driver(bool gpuBound)
    {
        var a = TessellationAdvisor.Advise(TessellationDriverMode.AppControlled, gpuBound,
            gameKnownToOverTessellate: true);
        Assert.Equal(TessellationVerdict.CapInDriverForOverTessellation, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Over_tessellating_already_capped_is_good(bool gpuBound)
    {
        var a = TessellationAdvisor.Advise(TessellationDriverMode.Override, gpuBound,
            gameKnownToOverTessellate: true);
        Assert.Equal(TessellationVerdict.OverrideAlreadySetGood, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Blanket_override_on_normal_game_is_reconsidered(bool gpuBound)
    {
        var a = TessellationAdvisor.Advise(TessellationDriverMode.Override, gpuBound,
            gameKnownToOverTessellate: false);
        Assert.Equal(TessellationVerdict.OverrideBlanketReconsider, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void App_controlled_gpu_bound_is_modest_in_game_lever()
    {
        var a = TessellationAdvisor.Advise(TessellationDriverMode.AppControlled,
            gpuBoundWantsMoreFrames: true, gameKnownToOverTessellate: false);
        Assert.Equal(TessellationVerdict.AppControlledLowerInGameModest, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void App_controlled_with_headroom_is_fine()
    {
        var a = TessellationAdvisor.Advise(TessellationDriverMode.AppControlled,
            gpuBoundWantsMoreFrames: false, gameKnownToOverTessellate: false);
        Assert.Equal(TessellationVerdict.AppControlledFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (TessellationDriverMode mode in System.Enum.GetValues(typeof(TessellationDriverMode)))
            foreach (var gpuBound in new[] { true, false })
                foreach (var over in new[] { true, false })
                {
                    var advice = TessellationAdvisor.Advise(mode, gpuBound, over).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
