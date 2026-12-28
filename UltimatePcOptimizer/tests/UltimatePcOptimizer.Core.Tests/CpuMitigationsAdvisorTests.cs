using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CpuMitigationsAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Enabled_keeps_for_security(bool modernCpu)
    {
        var a = CpuMitigationsAdvisor.Advise(mitigationsDisabled: false, modernCpuWithHardwareFixes: modernCpu);
        Assert.Equal(CpuMitigationsVerdict.EnabledKeepForSecurity, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_modern_cpu_reenable_little_gain()
    {
        var a = CpuMitigationsAdvisor.Advise(mitigationsDisabled: true, modernCpuWithHardwareFixes: true);
        Assert.Equal(CpuMitigationsVerdict.DisabledReenableLittleGain, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_older_cpu_reenable_recommended()
    {
        var a = CpuMitigationsAdvisor.Advise(mitigationsDisabled: true, modernCpuWithHardwareFixes: false);
        Assert.Equal(CpuMitigationsVerdict.DisabledTradeoffReenableRecommended, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Never_recommends_disabling_and_never_promises_fps()
    {
        foreach (var disabled in new[] { true, false })
            foreach (var modern in new[] { true, false })
            {
                var a = CpuMitigationsAdvisor.Advise(disabled, modern);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                // Le conseil ne doit jamais proposer de DÉSACTIVER les atténuations :
                // toute action suggérée va vers la réactivation (biais sécurité).
                if (a.ChangeSuggested)
                    Assert.Contains("activ", a.Advice);
            }
    }
}
