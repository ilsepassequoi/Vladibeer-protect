using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ValidatedPerformanceReportTests
{
    private static CaptureComparabilityResult Comparable() =>
        new(CaptureComparability.Comparable, new List<string>(), new List<string>(), "Captures comparables.");

    private static CaptureComparabilityResult WithCaveats(params string[] caveats) =>
        new(CaptureComparability.ComparableWithCaveats, new List<string>(), new List<string>(caveats),
            "Comparables avec réserves.");

    private static CaptureComparabilityResult NotComparable(params string[] blockers) =>
        new(CaptureComparability.NotComparable, new List<string>(blockers), new List<string>(),
            "Captures non comparables.");

    private static FrametimeComparison Comparison(FrametimeVerdict v, string explanation) =>
        new(v, 5.0, 3.0, 4.0, explanation);

    [Fact]
    public void Not_comparable_refuses_to_claim_a_measured_gain()
    {
        var gain = Comparison(FrametimeVerdict.Improved, "Gain réel : +5,0 FPS de moyenne.");
        var r = ValidatedPerformanceReport.Conclude(NotComparable("applications différentes"), gain);

        Assert.Equal(ValidatedPerformanceOutcome.NotComparable, r.Outcome);
        Assert.Contains("refusée", r.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Gain réel", r.Summary);
        Assert.Contains("applications différentes", r.Summary);
        Assert.Contains("applications différentes", r.Blockers);
    }

    [Fact]
    public void Comparable_and_improved_passes_the_gain_through()
    {
        var r = ValidatedPerformanceReport.Conclude(
            Comparable(), Comparison(FrametimeVerdict.Improved, "Gain réel : +5,0 FPS de moyenne."));
        Assert.Equal(ValidatedPerformanceOutcome.Improved, r.Outcome);
        Assert.False(r.HasCaveats);
        Assert.Contains("Gain réel", r.Summary);
    }

    [Fact]
    public void Comparable_and_regressed_reports_regression()
    {
        var r = ValidatedPerformanceReport.Conclude(
            Comparable(), Comparison(FrametimeVerdict.Regressed, "Recul réel : -5,0 FPS de moyenne."));
        Assert.Equal(ValidatedPerformanceOutcome.Regressed, r.Outcome);
    }

    [Fact]
    public void Inconclusive_becomes_no_real_change()
    {
        var r = ValidatedPerformanceReport.Conclude(
            Comparable(), Comparison(FrametimeVerdict.Inconclusive, "Écart dans la marge de variabilité."));
        Assert.Equal(ValidatedPerformanceOutcome.NoRealChange, r.Outcome);
    }

    [Fact]
    public void Not_enough_data_is_preserved()
    {
        var r = ValidatedPerformanceReport.Conclude(
            Comparable(), Comparison(FrametimeVerdict.NotEnoughData, "Capture trop courte."));
        Assert.Equal(ValidatedPerformanceOutcome.NotEnoughData, r.Outcome);
    }

    [Fact]
    public void Caveats_are_kept_and_appended_to_the_summary()
    {
        var r = ValidatedPerformanceReport.Conclude(
            WithCaveats("léger déséquilibre de taille", "2 % d'images perdues"),
            Comparison(FrametimeVerdict.Improved, "Gain réel : +5,0 FPS de moyenne."));
        Assert.Equal(ValidatedPerformanceOutcome.Improved, r.Outcome);
        Assert.True(r.HasCaveats);
        Assert.Contains("À nuancer", r.Summary);
        Assert.Contains("léger déséquilibre de taille", r.Summary);
        Assert.Equal(2, r.Caveats.Count);
    }

    [Fact]
    public void Plain_comparable_has_no_caveats()
    {
        var r = ValidatedPerformanceReport.Conclude(
            Comparable(), Comparison(FrametimeVerdict.Improved, "Gain réel : +5,0 FPS de moyenne."));
        Assert.False(r.HasCaveats);
        Assert.DoesNotContain("À nuancer", r.Summary);
    }

    [Fact]
    public void Not_comparable_without_explicit_blockers_falls_back_to_summary()
    {
        var r = ValidatedPerformanceReport.Conclude(
            NotComparable(), Comparison(FrametimeVerdict.Improved, "Gain réel : +5,0 FPS de moyenne."));
        Assert.Equal(ValidatedPerformanceOutcome.NotComparable, r.Outcome);
        Assert.Contains("non comparables", r.Summary, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() =>
            ValidatedPerformanceReport.Conclude(null!, Comparison(FrametimeVerdict.Improved, "x")));
        Assert.Throws<ArgumentNullException>(() =>
            ValidatedPerformanceReport.Conclude(Comparable(), null!));
    }
}
