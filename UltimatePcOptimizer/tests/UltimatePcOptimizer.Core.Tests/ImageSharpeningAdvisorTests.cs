using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ImageSharpeningAdvisorTests
{
    [Fact]
    public void Over_sharpened_suggests_reducing()
    {
        var a = ImageSharpeningAdvisor.Advise(sharpeningEnabled: true, upscalingActive: false, overSharpenedArtifacts: true);
        Assert.Equal(ImageSharpeningVerdict.ReduceOverSharpened, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_and_clean_is_kept()
    {
        var a = ImageSharpeningAdvisor.Advise(sharpeningEnabled: true, upscalingActive: true, overSharpenedArtifacts: false);
        Assert.Equal(ImageSharpeningVerdict.EnabledLooksGoodKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_while_upscaling_suggests_enabling()
    {
        var a = ImageSharpeningAdvisor.Advise(sharpeningEnabled: false, upscalingActive: true, overSharpenedArtifacts: false);
        Assert.Equal(ImageSharpeningVerdict.EnableToRecoverUpscaleCrispness, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_at_native_is_optional()
    {
        var a = ImageSharpeningAdvisor.Advise(sharpeningEnabled: false, upscalingActive: false, overSharpenedArtifacts: false);
        Assert.Equal(ImageSharpeningVerdict.OptionalAtNativeCosmetic, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Over_sharpened_wins_even_when_upscaling()
    {
        var a = ImageSharpeningAdvisor.Advise(sharpeningEnabled: true, upscalingActive: true, overSharpenedArtifacts: true);
        Assert.Equal(ImageSharpeningVerdict.ReduceOverSharpened, a.Verdict);
    }

    [Fact]
    public void Only_suggests_change_to_reduce_or_to_enable_with_upscaling()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var upscale in new[] { true, false })
                foreach (var over in new[] { true, false })
                {
                    var a = ImageSharpeningAdvisor.Advise(enabled, upscale, over);
                    bool expected = (enabled && over) || (!enabled && upscale);
                    Assert.Equal(expected, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
