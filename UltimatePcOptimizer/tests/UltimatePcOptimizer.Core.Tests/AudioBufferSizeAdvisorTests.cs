using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AudioBufferSizeAdvisorTests
{
    [Fact]
    public void Not_adjustable_means_no_action()
    {
        foreach (var crackle in new[] { true, false })
            foreach (var latency in new[] { true, false })
            {
                var a = AudioBufferSizeAdvisor.Advise(bufferSettingAdjustable: false, cracklingOrDropouts: crackle, latencySensitiveMonitoring: latency);
                Assert.Equal(AudioBufferSizeVerdict.NotExposedNoAction, a.Verdict);
                Assert.False(a.ChangeSuggested);
            }
    }

    [Fact]
    public void Crackling_raises_the_buffer()
    {
        foreach (var latency in new[] { true, false })
        {
            var a = AudioBufferSizeAdvisor.Advise(bufferSettingAdjustable: true, cracklingOrDropouts: true, latencySensitiveMonitoring: latency);
            Assert.Equal(AudioBufferSizeVerdict.RaiseBufferToStopCrackle, a.Verdict);
            Assert.True(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Stable_with_latency_need_is_optional_lower()
    {
        var a = AudioBufferSizeAdvisor.Advise(bufferSettingAdjustable: true, cracklingOrDropouts: false, latencySensitiveMonitoring: true);
        Assert.Equal(AudioBufferSizeVerdict.StableOptionalLowerForLatency, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Stable_without_latency_need_is_left_alone()
    {
        var a = AudioBufferSizeAdvisor.Advise(bufferSettingAdjustable: true, cracklingOrDropouts: false, latencySensitiveMonitoring: false);
        Assert.Equal(AudioBufferSizeVerdict.BufferFineNoChange, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_only_when_adjustable_and_crackling_and_never_promises_fps()
    {
        foreach (var adjustable in new[] { true, false })
            foreach (var crackle in new[] { true, false })
                foreach (var latency in new[] { true, false })
                {
                    var a = AudioBufferSizeAdvisor.Advise(adjustable, crackle, latency);
                    bool expectChange = adjustable && crackle;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
