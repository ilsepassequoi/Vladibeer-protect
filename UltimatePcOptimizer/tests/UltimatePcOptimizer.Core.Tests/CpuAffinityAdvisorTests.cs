using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CpuAffinityAdvisorTests
{
    [Fact]
    public void Homogeneous_without_manual_affinity_leaves_default()
    {
        var a = CpuAffinityAdvisor.Advise(isHybrid: false, manualAffinityConfigured: false);
        Assert.Equal(CpuAffinityVerdict.HomogeneousLeaveDefault, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("Rien à régler", a.Advice);
    }

    [Fact]
    public void Homogeneous_with_manual_affinity_is_flagged_risky()
    {
        var a = CpuAffinityAdvisor.Advise(isHybrid: false, manualAffinityConfigured: true);
        Assert.Equal(CpuAffinityVerdict.HomogeneousManualRisky, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("revenez à l'affinité par défaut", a.Advice);
    }

    [Fact]
    public void Hybrid_without_manual_override_defers_to_scheduler()
    {
        var a = CpuAffinityAdvisor.Advise(isHybrid: true, manualAffinityConfigured: false);
        Assert.Equal(CpuAffinityVerdict.HybridLeaveToScheduler, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("Thread Director", a.Advice);
    }

    [Fact]
    public void Hybrid_with_manual_override_is_case_by_case()
    {
        var a = CpuAffinityAdvisor.Advise(isHybrid: true, manualAffinityConfigured: true);
        Assert.Equal(CpuAffinityVerdict.HybridManualCaseByCase, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("au cas par cas", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var hybrid in new[] { true, false })
            foreach (var manual in new[] { true, false })
            {
                var advice = CpuAffinityAdvisor.Advise(hybrid, manual).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
