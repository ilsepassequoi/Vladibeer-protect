using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FirmwareTuningReportTests
{
    private static SmtAdvice Smt(bool enabled) => SimultaneousMultithreadingAdvisor.Advise(enabled);
    private static MemoryProfileAdvice Mem(bool available, bool enabled) =>
        MemoryProfileAdvisor.Advise(available, enabled);
    private static ResizableBarAdvice Bar(bool supports, bool enabled, bool platformReady) =>
        ResizableBarAdvisor.Advise(supports, enabled, platformReady);

    [Fact]
    public void All_in_good_state_is_tuned()
    {
        var r = FirmwareTuningReport.Evaluate(
            Smt(true), Mem(true, true), Bar(true, true, true));
        Assert.Equal(FirmwareTuningReadiness.Tuned, r.Readiness);
        Assert.Contains("rien a changer", r.Summary);
    }

    [Fact]
    public void No_levers_available_is_still_tuned_with_smt_on()
    {
        // Pas de profil XMP, BAR non compatible, SMT activé → rien d'actionnable.
        var r = FirmwareTuningReport.Evaluate(
            Smt(true), Mem(false, false), Bar(false, false, false));
        Assert.Equal(FirmwareTuningReadiness.Tuned, r.Readiness);
        Assert.Equal(Smt(true).Advice, r.PrimaryStep);
    }

    [Fact]
    public void Smt_disabled_takes_priority_over_memory_and_bar()
    {
        var smt = Smt(false);               // ChangeSuggested
        var mem = Mem(true, false);          // ChangeSuggested
        var bar = Bar(true, false, true);    // ChangeSuggested
        var r = FirmwareTuningReport.Evaluate(smt, mem, bar);
        Assert.Equal(FirmwareTuningReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(smt.Advice, r.PrimaryStep); // SMT en premier
    }

    [Fact]
    public void Memory_profile_is_next_when_smt_is_fine()
    {
        var smt = Smt(true);                 // no change
        var mem = Mem(true, false);          // ChangeSuggested
        var bar = Bar(true, false, true);    // ChangeSuggested
        var r = FirmwareTuningReport.Evaluate(smt, mem, bar);
        Assert.Equal(FirmwareTuningReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(mem.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Resizable_bar_is_last_when_smt_and_memory_are_fine()
    {
        var smt = Smt(true);                 // no change
        var mem = Mem(true, true);           // no change
        var bar = Bar(true, false, true);    // ChangeSuggested
        var r = FirmwareTuningReport.Evaluate(smt, mem, bar);
        Assert.Equal(FirmwareTuningReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(bar.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Summary_lists_all_three_sub_verdicts_and_the_ordering_note()
    {
        var r = FirmwareTuningReport.Evaluate(
            Smt(false), Mem(true, false), Bar(true, false, true));
        Assert.Contains("SMT/HT :", r.Summary);
        Assert.Contains("Profil mémoire XMP/EXPO :", r.Summary);
        Assert.Contains("Resizable BAR :", r.Summary);
        Assert.Contains("en dernier", r.Summary);
    }

    [Fact]
    public void Evaluate_rejects_null_sub_advices()
    {
        Assert.Throws<ArgumentNullException>(() =>
            FirmwareTuningReport.Evaluate(null!, Mem(true, true), Bar(true, true, true)));
        Assert.Throws<ArgumentNullException>(() =>
            FirmwareTuningReport.Evaluate(Smt(true), null!, Bar(true, true, true)));
        Assert.Throws<ArgumentNullException>(() =>
            FirmwareTuningReport.Evaluate(Smt(true), Mem(true, true), null!));
    }

    [Fact]
    public void Never_promises_fps_across_combinations()
    {
        foreach (var smtOn in new[] { true, false })
            foreach (var memAvail in new[] { true, false })
                foreach (var memOn in new[] { true, false })
                    foreach (var barSup in new[] { true, false })
                        foreach (var barOn in new[] { true, false })
                            foreach (var plat in new[] { true, false })
                            {
                                var r = FirmwareTuningReport.Evaluate(
                                    Smt(smtOn), Mem(memAvail, memOn), Bar(barSup, barOn, plat));
                                Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep),
                                    $"Promesse de FPS (étape) : « {r.PrimaryStep} »");
                                Assert.False(FpsClaimDetector.ContainsClaim(r.Summary),
                                    $"Promesse de FPS (résumé) : « {r.Summary} »");
                            }
    }
}
