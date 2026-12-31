using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FastStartupAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Disabled_is_clean_whatever_the_boot_layout(bool dualBoot)
    {
        var a = FastStartupAdvisor.Advise(fastStartupEnabled: false, dualBootPresent: dualBoot);
        Assert.Equal(FastStartupVerdict.DisabledClean, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("démarrage à froid", a.Advice);
    }

    [Fact]
    public void Enabled_with_dual_boot_should_be_disabled_for_reliability()
    {
        var a = FastStartupAdvisor.Advise(fastStartupEnabled: true, dualBootPresent: true);
        Assert.Equal(FastStartupVerdict.EnabledDualBootDisable, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("fiabilité", a.Advice);
    }

    [Fact]
    public void Enabled_single_os_is_optional_not_an_optimization()
    {
        var a = FastStartupAdvisor.Advise(fastStartupEnabled: true, dualBootPresent: false);
        Assert.Equal(FastStartupVerdict.EnabledGeneralOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("optionnel", a.Advice);
        Assert.Contains("pas une optimisation", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var dualBoot in new[] { true, false })
            {
                var advice = FastStartupAdvisor.Advise(enabled, dualBoot).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
