using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ChromaSubsamplingAdvisorTests
{
    [Fact]
    public void Full_444_is_crisp_no_change()
    {
        var a = ChromaSubsamplingAdvisor.Advise(ChromaFormat.Full444);
        Assert.Equal(ChromaSubsamplingVerdict.FullChromaCrisp, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Reduced_422_suggests_returning_to_444()
    {
        var a = ChromaSubsamplingAdvisor.Advise(ChromaFormat.Reduced422);
        Assert.Equal(ChromaSubsamplingVerdict.ReducedChromaSlightBlur, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("4:4:4", a.Advice);
    }

    [Fact]
    public void Reduced_420_suggests_returning_to_444()
    {
        var a = ChromaSubsamplingAdvisor.Advise(ChromaFormat.Reduced420);
        Assert.Equal(ChromaSubsamplingVerdict.HeavilyReducedChromaBlur, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Reduced_formats_explain_the_bandwidth_tradeoff()
    {
        Assert.Contains("bande passante", ChromaSubsamplingAdvisor.Advise(ChromaFormat.Reduced422).Advice);
        Assert.Contains("bande passante", ChromaSubsamplingAdvisor.Advise(ChromaFormat.Reduced420).Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_formats()
    {
        foreach (var format in new[] { ChromaFormat.Full444, ChromaFormat.Reduced422, ChromaFormat.Reduced420 })
        {
            var advice = ChromaSubsamplingAdvisor.Advise(format).Advice;
            Assert.False(string.IsNullOrWhiteSpace(advice));
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
        }
    }
}
