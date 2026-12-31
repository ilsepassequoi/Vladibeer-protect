using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PeripheralConnectionReportTests
{
    private static MouseConnectionAdvice Mouse(bool flagged) =>
        MouseConnectionAdvisor.Advise(
            flagged ? MouseConnection.Bluetooth : MouseConnection.Wired,
            flagged ? UsageScenario.Competitive : UsageScenario.General);

    private static ControllerConnectionAdvice Controller(bool flagged) =>
        ControllerConnectionAdvisor.Advise(
            flagged ? ControllerConnection.Bluetooth : ControllerConnection.Wired,
            flagged ? UsageScenario.Competitive : UsageScenario.General);

    private static HeadsetAudioConnectionAdvice Headset(bool flagged) =>
        HeadsetAudioConnectionAdvisor.Advise(
            flagged ? AudioConnectionType.Bluetooth : AudioConnectionType.Wired,
            micInUse: false,
            flagged ? UsageScenario.Competitive : UsageScenario.General);

    [Fact]
    public void Helpers_have_expected_change_flags()
    {
        Assert.False(Mouse(false).ChangeSuggested);
        Assert.True(Mouse(true).ChangeSuggested);
        Assert.False(Controller(false).ChangeSuggested);
        Assert.True(Controller(true).ChangeSuggested);
        Assert.False(Headset(false).ChangeSuggested);
        Assert.True(Headset(true).ChangeSuggested);
    }

    [Fact]
    public void All_wired_is_ready_with_zero_flagged()
    {
        var r = PeripheralConnectionReport.Evaluate(Mouse(false), Controller(false), Headset(false));
        Assert.Equal(PeripheralConnectionReadiness.AllConnectionsLowLatency, r.Readiness);
        Assert.Equal(0, r.FlaggedConnectionCount);
    }

    [Fact]
    public void Any_flagged_connection_needs_reconsidering()
    {
        var r = PeripheralConnectionReport.Evaluate(Mouse(false), Controller(true), Headset(false));
        Assert.Equal(PeripheralConnectionReadiness.ConnectionsToReconsider, r.Readiness);
        Assert.Equal(1, r.FlaggedConnectionCount);
    }

    [Fact]
    public void Primary_step_follows_mouse_controller_headset_priority()
    {
        // All flagged -> mouse wins.
        var all = PeripheralConnectionReport.Evaluate(Mouse(true), Controller(true), Headset(true));
        Assert.Equal(3, all.FlaggedConnectionCount);
        Assert.Equal(Mouse(true).Advice, all.PrimaryStep);

        // Controller + headset flagged (mouse ok) -> controller wins.
        var ctrl = PeripheralConnectionReport.Evaluate(Mouse(false), Controller(true), Headset(true));
        Assert.Equal(Controller(true).Advice, ctrl.PrimaryStep);

        // Only headset flagged -> headset wins.
        var head = PeripheralConnectionReport.Evaluate(Mouse(false), Controller(false), Headset(true));
        Assert.Equal(Headset(true).Advice, head.PrimaryStep);
    }

    [Fact]
    public void Null_inputs_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => PeripheralConnectionReport.Evaluate(null!, Controller(false), Headset(false)));
        Assert.Throws<ArgumentNullException>(() => PeripheralConnectionReport.Evaluate(Mouse(false), null!, Headset(false)));
        Assert.Throws<ArgumentNullException>(() => PeripheralConnectionReport.Evaluate(Mouse(false), Controller(false), null!));
    }

    [Fact]
    public void Never_promises_fps_on_step_or_summary()
    {
        foreach (var m in new[] { true, false })
            foreach (var c in new[] { true, false })
                foreach (var h in new[] { true, false })
                {
                    var r = PeripheralConnectionReport.Evaluate(Mouse(m), Controller(c), Headset(h));
                    Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"Étape : « {r.PrimaryStep} »");
                    Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Résumé : « {r.Summary} »");
                }
    }
}
