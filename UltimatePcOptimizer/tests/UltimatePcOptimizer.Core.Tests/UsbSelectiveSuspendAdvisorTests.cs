using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class UsbSelectiveSuspendAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Disabled_is_fine_and_not_flagged_for_change(bool onBattery)
    {
        var a = UsbSelectiveSuspendAdvisor.Advise(usbSelectiveSuspendEnabled: false, onBattery: onBattery,
            peripheralHiccupsReported: false);
        Assert.Equal(UsbSelectiveSuspendVerdict.DisabledFineOnAcDesktop, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Symptoms_make_disabling_a_targeted_suggestion(bool onBattery)
    {
        var a = UsbSelectiveSuspendAdvisor.Advise(usbSelectiveSuspendEnabled: true, onBattery: onBattery,
            peripheralHiccupsReported: true);
        Assert.Equal(UsbSelectiveSuspendVerdict.EnabledSymptomsConsiderDisable, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("réveil", a.Advice);
    }

    [Fact]
    public void Enabled_on_battery_without_symptoms_is_kept()
    {
        var a = UsbSelectiveSuspendAdvisor.Advise(usbSelectiveSuspendEnabled: true, onBattery: true,
            peripheralHiccupsReported: false);
        Assert.Equal(UsbSelectiveSuspendVerdict.EnabledKeepOnBattery, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("autonomie", a.Advice);
    }

    [Fact]
    public void Enabled_on_ac_without_symptoms_is_optional()
    {
        var a = UsbSelectiveSuspendAdvisor.Advise(usbSelectiveSuspendEnabled: true, onBattery: false,
            peripheralHiccupsReported: false);
        Assert.Equal(UsbSelectiveSuspendVerdict.EnabledNoSymptomsOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("optionnel", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var onBattery in new[] { true, false })
                foreach (var hiccups in new[] { true, false })
                {
                    var advice = UsbSelectiveSuspendAdvisor.Advise(enabled, onBattery, hiccups).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
