using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ChromaKeyAdvisorTests
{
    [Fact]
    public void No_removal_means_nothing_to_do()
    {
        foreach (var tight in new[] { true, false })
        {
            var a = ChromaKeyAdvisor.Advise(BackgroundRemovalMethod.None, tight);
            Assert.Equal(ChromaKeyVerdict.NotUsingKeyingNothingToDo, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Chroma_key_with_screen_is_lightest_kept()
    {
        foreach (var tight in new[] { true, false })
        {
            var a = ChromaKeyAdvisor.Advise(BackgroundRemovalMethod.ChromaKeyWithScreen, tight);
            Assert.Equal(ChromaKeyVerdict.ChromaKeyWithScreenLightestKeep, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Chroma_key_without_screen_is_always_flagged()
    {
        foreach (var tight in new[] { true, false })
        {
            var a = ChromaKeyAdvisor.Advise(BackgroundRemovalMethod.ChromaKeyNoScreen, tight);
            Assert.Equal(ChromaKeyVerdict.ChromaKeyNeedsEvenBackdrop, a.Verdict);
            Assert.True(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Ai_removal_is_flagged_only_when_resources_are_tight()
    {
        var tight = ChromaKeyAdvisor.Advise(BackgroundRemovalMethod.AiSoftwareRemoval, resourcesTight: true);
        Assert.Equal(ChromaKeyVerdict.AiRemovalHeavyConsiderGreenScreen, tight.Verdict);
        Assert.True(tight.ChangeSuggested);

        var roomy = ChromaKeyAdvisor.Advise(BackgroundRemovalMethod.AiSoftwareRemoval, resourcesTight: false);
        Assert.Equal(ChromaKeyVerdict.AiRemovalFineWithHeadroom, roomy.Verdict);
        Assert.False(roomy.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_and_advice_is_populated()
    {
        foreach (var method in new[] { BackgroundRemovalMethod.None, BackgroundRemovalMethod.ChromaKeyWithScreen,
                     BackgroundRemovalMethod.ChromaKeyNoScreen, BackgroundRemovalMethod.AiSoftwareRemoval })
            foreach (var tight in new[] { true, false })
            {
                var a = ChromaKeyAdvisor.Advise(method, tight);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
