using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class IngestServerAdvisorTests
{
    [Fact]
    public void Drops_with_pinned_untested_server_tests_and_switches()
    {
        var a = IngestServerAdvisor.Advise(networkDroppedFrames: true, serverManuallyPinned: true, serverTestedAsBest: false);
        Assert.Equal(IngestServerVerdict.TestAndSwitchServer, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Drops_on_auto_selection_pins_tested_server()
    {
        foreach (var tested in new[] { true, false })
        {
            var a = IngestServerAdvisor.Advise(networkDroppedFrames: true, serverManuallyPinned: false, serverTestedAsBest: tested);
            Assert.Equal(IngestServerVerdict.PinTestedServerIfAutoDrops, a.Verdict);
            Assert.True(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Drops_with_best_tested_server_points_upstream()
    {
        var a = IngestServerAdvisor.Advise(networkDroppedFrames: true, serverManuallyPinned: true, serverTestedAsBest: true);
        Assert.Equal(IngestServerVerdict.DroppedFramesLookBeyondServer, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void No_drops_but_pinned_untested_is_advisory()
    {
        var a = IngestServerAdvisor.Advise(networkDroppedFrames: false, serverManuallyPinned: true, serverTestedAsBest: false);
        Assert.Equal(IngestServerVerdict.VerifyPinnedServerNoSymptom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void No_drops_with_sound_selection_is_fine()
    {
        // auto (regardless of tested) or pinned+tested
        Assert.Equal(IngestServerVerdict.ServerSelectionFine,
            IngestServerAdvisor.Advise(false, serverManuallyPinned: false, serverTestedAsBest: false).Verdict);
        Assert.Equal(IngestServerVerdict.ServerSelectionFine,
            IngestServerAdvisor.Advise(false, serverManuallyPinned: false, serverTestedAsBest: true).Verdict);
        Assert.Equal(IngestServerVerdict.ServerSelectionFine,
            IngestServerAdvisor.Advise(false, serverManuallyPinned: true, serverTestedAsBest: true).Verdict);
    }

    [Fact]
    public void Change_matches_expected_and_never_promises_fps()
    {
        foreach (var drops in new[] { true, false })
            foreach (var pinned in new[] { true, false })
                foreach (var tested in new[] { true, false })
                {
                    var a = IngestServerAdvisor.Advise(drops, pinned, tested);
                    bool expectChange = drops && (!pinned || !tested);
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
