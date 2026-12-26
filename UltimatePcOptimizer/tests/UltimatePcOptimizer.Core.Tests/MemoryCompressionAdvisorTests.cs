using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MemoryCompressionAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Enabled_is_default_healthy_whatever_the_ram(bool ampleRam)
    {
        var a = MemoryCompressionAdvisor.Advise(memoryCompressionEnabled: true, amplePhysicalMemoryForWorkload: ampleRam);
        Assert.Equal(MemoryCompressionVerdict.EnabledDefaultHealthy, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_with_ample_ram_is_low_impact()
    {
        var a = MemoryCompressionAdvisor.Advise(memoryCompressionEnabled: false, amplePhysicalMemoryForWorkload: true);
        Assert.Equal(MemoryCompressionVerdict.DisabledAmpleRamLowImpact, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("faible enjeu", a.Advice);
    }

    [Fact]
    public void Disabled_with_tight_ram_should_be_reenabled()
    {
        var a = MemoryCompressionAdvisor.Advise(memoryCompressionEnabled: false, amplePhysicalMemoryForWorkload: false);
        Assert.Equal(MemoryCompressionVerdict.DisabledConstrainedReenable, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("pagine", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var ample in new[] { true, false })
            {
                var advice = MemoryCompressionAdvisor.Advise(enabled, ample).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
