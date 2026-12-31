using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AudioBitDepthAdvisorTests
{
    [Fact]
    public void Sixteen_bit_is_fine()
    {
        var a = AudioBitDepthAdvisor.Advise(AudioBitDepth.SixteenBit, cracklingOrGlitchesObserved: false);
        Assert.Equal(AudioBitDepthVerdict.SixteenFineForGaming, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(AudioBitDepth.TwentyFourBit)]
    [InlineData(AudioBitDepth.ThirtyTwoBitFloat)]
    public void Higher_without_glitches_is_harmless_not_faster(AudioBitDepth depth)
    {
        var a = AudioBitDepthAdvisor.Advise(depth, cracklingOrGlitchesObserved: false);
        Assert.Equal(AudioBitDepthVerdict.HigherHarmlessNotFaster, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(AudioBitDepth.TwentyFourBit)]
    [InlineData(AudioBitDepth.ThirtyTwoBitFloat)]
    public void Higher_with_glitches_suggests_default_format(AudioBitDepth depth)
    {
        var a = AudioBitDepthAdvisor.Advise(depth, cracklingOrGlitchesObserved: true);
        Assert.Equal(AudioBitDepthVerdict.HigherWithGlitchesTryDefault, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = AudioBitDepthAdvisor.Advise(AudioBitDepth.Unknown, cracklingOrGlitchesObserved: true);
        Assert.Equal(AudioBitDepthVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_suggests_change_for_higher_depth_with_glitches()
    {
        foreach (AudioBitDepth depth in System.Enum.GetValues(typeof(AudioBitDepth)))
            foreach (var glitches in new[] { true, false })
            {
                var a = AudioBitDepthAdvisor.Advise(depth, glitches);
                var higher = depth is AudioBitDepth.TwentyFourBit or AudioBitDepth.ThirtyTwoBitFloat;
                Assert.Equal(higher && glitches, a.ChangeSuggested);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
