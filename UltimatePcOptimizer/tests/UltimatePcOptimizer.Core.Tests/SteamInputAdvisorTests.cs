using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SteamInputAdvisorTests
{
    [Fact]
    public void Enabled_redundant_on_native_controller_is_disabled()
    {
        var a = SteamInputAdvisor.Advise(steamInputEnabled: true, controllerWorksNatively: true, needsRemappingOrCompat: false);
        Assert.Equal(SteamInputVerdict.DisableRedundantLayer, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_and_needed_for_remap_is_kept()
    {
        var a = SteamInputAdvisor.Advise(steamInputEnabled: true, controllerWorksNatively: true, needsRemappingOrCompat: true);
        Assert.Equal(SteamInputVerdict.KeepForCompatOrRemap, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_and_needed_for_compat_is_kept()
    {
        var a = SteamInputAdvisor.Advise(steamInputEnabled: true, controllerWorksNatively: false, needsRemappingOrCompat: false);
        Assert.Equal(SteamInputVerdict.KeepForCompatOrRemap, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_but_needed_for_compat_is_enabled()
    {
        var a = SteamInputAdvisor.Advise(steamInputEnabled: false, controllerWorksNatively: false, needsRemappingOrCompat: false);
        Assert.Equal(SteamInputVerdict.EnableForCompatOrRemap, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_but_wanted_for_remap_is_enabled()
    {
        var a = SteamInputAdvisor.Advise(steamInputEnabled: false, controllerWorksNatively: true, needsRemappingOrCompat: true);
        Assert.Equal(SteamInputVerdict.EnableForCompatOrRemap, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_native_no_remap_is_fine()
    {
        var a = SteamInputAdvisor.Advise(steamInputEnabled: false, controllerWorksNatively: true, needsRemappingOrCompat: false);
        Assert.Equal(SteamInputVerdict.DisabledAndNativeFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_matches_mismatch_between_enabled_and_beneficial_and_never_promises_fps()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var native in new[] { true, false })
                foreach (var needs in new[] { true, false })
                {
                    var a = SteamInputAdvisor.Advise(enabled, native, needs);
                    bool beneficial = needs || !native;
                    bool expectChange = enabled != beneficial;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
