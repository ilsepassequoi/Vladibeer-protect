using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FrametimeTrimmerTests
{
    // n images de `ms` chacune.
    private static List<double> Flat(int n, double ms) => Enumerable.Repeat(ms, n).ToList();

    [Fact]
    public void Removes_the_leading_warmup_window()
    {
        // 2000 images à 8 ms = 16 000 ms. Retrait de 3000 ms => ~375 images retirées.
        var frames = Flat(2000, 8.0);
        var r = FrametimeTrimmer.TrimWarmup(frames, warmupMs: 3000);

        Assert.True(r.Applied);
        Assert.Equal(375, r.FramesRemoved);                 // 375 * 8 = 3000
        Assert.Equal(2000 - 375, r.Frametimes.Count);
        Assert.True(r.RemovedDurationMs >= 3000);
    }

    [Fact]
    public void Keeps_the_capture_whole_when_trimming_would_leave_too_few()
    {
        // 1100 images à 8 ms : retirer 3 s (~375) laisserait < 1000 -> pas de retrait.
        var frames = Flat(1100, 8.0);
        var r = FrametimeTrimmer.TrimWarmup(frames, warmupMs: 3000);

        Assert.False(r.Applied);
        Assert.Equal(0, r.FramesRemoved);
        Assert.Equal(1100, r.Frametimes.Count);
        Assert.Contains("gardée entière", r.Note);
    }

    [Fact]
    public void Zero_warmup_removes_nothing()
    {
        var frames = Flat(2000, 8.0);
        var r = FrametimeTrimmer.TrimWarmup(frames, warmupMs: 0);
        Assert.False(r.Applied);
        Assert.Equal(2000, r.Frametimes.Count);
        Assert.Contains("Aucun échauffement", r.Note);
    }

    [Fact]
    public void Invalid_leading_values_do_not_end_the_window_early()
    {
        // Deux valeurs non valides au début ne doivent pas compter dans la durée retirée,
        // mais sont tout de même écartées en tête.
        var frames = new List<double> { double.NaN, -5.0 };
        frames.AddRange(Flat(2000, 8.0));
        var r = FrametimeTrimmer.TrimWarmup(frames, warmupMs: 3000);

        Assert.True(r.Applied);
        Assert.Equal(2 + 375, r.FramesRemoved);             // 2 invalides + 375 valides pour 3000 ms
        Assert.True(r.RemovedDurationMs >= 3000);
    }

    [Fact]
    public void Trimmed_output_feeds_the_analyzer()
    {
        var frames = Flat(5000, 8.0);
        var r = FrametimeTrimmer.TrimWarmup(frames);
        var stats = FrametimeAnalyzer.Analyze(r.Frametimes);

        Assert.True(r.Applied);
        Assert.True(stats.IsConclusive());
    }

    [Fact]
    public void Capture_shorter_than_the_window_is_not_trimmed()
    {
        var frames = Flat(100, 8.0); // 800 ms < 3000 ms de fenêtre
        var r = FrametimeTrimmer.TrimWarmup(frames, warmupMs: 3000);
        Assert.False(r.Applied);
        Assert.Equal(100, r.Frametimes.Count);
    }

    [Fact]
    public void Negative_warmup_throws()
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => FrametimeTrimmer.TrimWarmup(Flat(2000, 8.0), warmupMs: -1));

    [Fact]
    public void Null_input_throws()
        => Assert.Throws<ArgumentNullException>(() => FrametimeTrimmer.TrimWarmup(null!));
}
