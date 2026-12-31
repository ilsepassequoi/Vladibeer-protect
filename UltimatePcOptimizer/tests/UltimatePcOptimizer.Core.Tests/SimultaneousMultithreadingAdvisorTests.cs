using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SimultaneousMultithreadingAdvisorTests
{
    [Fact]
    public void Enabled_is_default_healthy_no_change()
    {
        var a = SimultaneousMultithreadingAdvisor.Advise(smtEnabled: true);
        Assert.Equal(SmtVerdict.EnabledDefaultHealthy, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_recommends_reenabling_as_a_myth()
    {
        var a = SimultaneousMultithreadingAdvisor.Advise(smtEnabled: false);
        Assert.Equal(SmtVerdict.DisabledReconsiderReenable, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("mythe", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_in_either_state()
    {
        foreach (var enabled in new[] { true, false })
        {
            var advice = SimultaneousMultithreadingAdvisor.Advise(enabled).Advice;
            Assert.False(string.IsNullOrWhiteSpace(advice));
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
        }
    }
}
