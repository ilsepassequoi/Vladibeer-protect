using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamEncoderReadinessReportTests
{
    // Débit : CBR en direct (correct, pas de changement)
    private static StreamRateControlAdvice RateOk() =>
        StreamRateControlAdvisor.Advise(RateControlMode.Cbr, liveStreaming: true);

    // Débit : VBR en direct → bascule en CBR (ChangeSuggested)
    private static StreamRateControlAdvice RateBad() =>
        StreamRateControlAdvisor.Advise(RateControlMode.Vbr, liveStreaming: true);

    // Préréglage : matériel qualité (bon, pas de changement)
    private static EncoderPresetAdvice PresetOk() =>
        EncoderPresetAdvisor.Advise(EncoderKind.Hardware, EncoderPresetSpeed.Slow, cpuHeadroomTight: false);

    // Préréglage : logiciel lourd + CPU serré → alléger (SoftwareTooHeavyReduce)
    private static EncoderPresetAdvice PresetTooHeavy() =>
        EncoderPresetAdvisor.Advise(EncoderKind.Software, EncoderPresetSpeed.Slow, cpuHeadroomTight: true);

    // Préréglage : matériel rapide → monter en qualité (ChangeSuggested, non bloquant)
    private static EncoderPresetAdvice PresetRaiseQuality() =>
        EncoderPresetAdvisor.Advise(EncoderKind.Hardware, EncoderPresetSpeed.Fast, cpuHeadroomTight: false);

    private static BFramesAdvice BOk() => BFramesAdvisor.Advise(2, liveStreaming: true);
    private static BFramesAdvice BHighLive() => BFramesAdvisor.Advise(8, liveStreaming: true);

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => StreamEncoderReadinessReport.Evaluate(null!, PresetOk(), BOk()));
        Assert.Throws<ArgumentNullException>(() => StreamEncoderReadinessReport.Evaluate(RateOk(), null!, BOk()));
        Assert.Throws<ArgumentNullException>(() => StreamEncoderReadinessReport.Evaluate(RateOk(), PresetOk(), null!));
    }

    [Fact]
    public void All_healthy_is_ready()
    {
        var r = StreamEncoderReadinessReport.Evaluate(RateOk(), PresetOk(), BOk());
        Assert.Equal(StreamEncoderReadiness.Ready, r.Readiness);
    }

    [Fact]
    public void Rate_control_change_makes_it_needs_fix_and_leads_step()
    {
        var rate = RateBad();
        var r = StreamEncoderReadinessReport.Evaluate(rate, PresetOk(), BOk());
        Assert.Equal(StreamEncoderReadiness.NeedsFix, r.Readiness);
        Assert.Equal(rate.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Preset_too_heavy_is_needs_fix_when_rate_ok()
    {
        var preset = PresetTooHeavy();
        var r = StreamEncoderReadinessReport.Evaluate(RateOk(), preset, BOk());
        Assert.Equal(StreamEncoderReadiness.NeedsFix, r.Readiness);
        Assert.Equal(preset.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Hardware_raise_quality_is_only_usable()
    {
        var preset = PresetRaiseQuality();
        var r = StreamEncoderReadinessReport.Evaluate(RateOk(), preset, BOk());
        Assert.Equal(StreamEncoderReadiness.Usable, r.Readiness);
        Assert.Equal(preset.Advice, r.PrimaryStep);
    }

    [Fact]
    public void High_bframes_alone_is_usable()
    {
        var b = BHighLive();
        var r = StreamEncoderReadinessReport.Evaluate(RateOk(), PresetOk(), b);
        Assert.Equal(StreamEncoderReadiness.Usable, r.Readiness);
        Assert.Equal(b.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Rate_control_takes_priority_over_preset_and_bframes()
    {
        var rate = RateBad();
        var r = StreamEncoderReadinessReport.Evaluate(rate, PresetTooHeavy(), BHighLive());
        Assert.Equal(StreamEncoderReadiness.NeedsFix, r.Readiness);
        Assert.Equal(rate.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Summary_lists_the_three_sub_verdicts()
    {
        var r = StreamEncoderReadinessReport.Evaluate(RateOk(), PresetOk(), BOk());
        Assert.Contains("Debit :", r.Summary);
        Assert.Contains("Prereglage :", r.Summary);
        Assert.Contains("Images B :", r.Summary);
    }

    [Fact]
    public void Never_promises_fps_across_combinations()
    {
        var rates = new[]
        {
            StreamRateControlAdvisor.Advise(RateControlMode.Cbr, true),
            StreamRateControlAdvisor.Advise(RateControlMode.Vbr, true),
            StreamRateControlAdvisor.Advise(RateControlMode.Cqp, false),
            StreamRateControlAdvisor.Advise(RateControlMode.Unknown, true)
        };
        var presets = new[]
        {
            EncoderPresetAdvisor.Advise(EncoderKind.Hardware, EncoderPresetSpeed.Fast, false),
            EncoderPresetAdvisor.Advise(EncoderKind.Software, EncoderPresetSpeed.Slow, true),
            EncoderPresetAdvisor.Advise(EncoderKind.Software, EncoderPresetSpeed.Balanced, false)
        };
        var bs = new[] { BFramesAdvisor.Advise(0, true), BFramesAdvisor.Advise(2, true), BFramesAdvisor.Advise(8, true) };

        foreach (var rate in rates)
            foreach (var preset in presets)
                foreach (var b in bs)
                {
                    var r = StreamEncoderReadinessReport.Evaluate(rate, preset, b);
                    Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"FPS dans l'étape : « {r.PrimaryStep} »");
                    Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"FPS dans le résumé : « {r.Summary} »");
                }
    }
}
