using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class HardwareAccelerationAdvisorTests
{
    [Fact]
    public void Enabled_without_conflict_is_kept()
    {
        var a = HardwareAccelerationAdvisor.Advise(appHardwareAccelerationEnabled: true, specificAppConflictsWithGame: false);
        Assert.Equal(HardwareAccelerationVerdict.KeepEnabledClosingAppsIsBetterLever, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_with_conflict_suggests_disabling_that_app()
    {
        var a = HardwareAccelerationAdvisor.Advise(appHardwareAccelerationEnabled: true, specificAppConflictsWithGame: true);
        Assert.Equal(HardwareAccelerationVerdict.DisableForConflictingApp, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_without_conflict_suggests_reenabling()
    {
        var a = HardwareAccelerationAdvisor.Advise(appHardwareAccelerationEnabled: false, specificAppConflictsWithGame: false);
        Assert.Equal(HardwareAccelerationVerdict.ReenableNoGamingReasonToKeepOff, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_for_known_conflict_is_fine()
    {
        var a = HardwareAccelerationAdvisor.Advise(appHardwareAccelerationEnabled: false, specificAppConflictsWithGame: true);
        Assert.Equal(HardwareAccelerationVerdict.DisabledForKnownConflictFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_only_on_conflict_mismatch_and_never_promises_fps()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var conflict in new[] { true, false })
            {
                var a = HardwareAccelerationAdvisor.Advise(enabled, conflict);
                // Changement suggéré ssi l'état ne correspond pas au conflit :
                // activé+conflit (couper) ou désactivé+pas de conflit (réactiver).
                Assert.Equal(enabled == conflict, a.ChangeSuggested);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
