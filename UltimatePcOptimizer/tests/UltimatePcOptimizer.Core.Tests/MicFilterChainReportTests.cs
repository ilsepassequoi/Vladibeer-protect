using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MicFilterChainReportTests
{
    // Suppression: Light with slack => LightGoodBalance (ChangeSuggested false).
    private static NoiseSuppressionAdvice SuppressionOk() =>
        MicNoiseSuppressionAdvisor.Advise(NoiseSuppressionMethod.Light, resourcesTight: false, UsageScenario.Streaming);

    // Suppression: Heavy with tight resources => HeavyCostlyConsiderLighter (ChangeSuggested true).
    private static NoiseSuppressionAdvice SuppressionFlagged() =>
        MicNoiseSuppressionAdvisor.Advise(NoiseSuppressionMethod.Heavy, resourcesTight: true, UsageScenario.Competitive);

    private static MicNoiseGateAdvice GateOk() =>
        MicNoiseGateAdvisor.Advise(gateEnabled: true, backgroundNoiseWhenIdle: false, gateClippingQuietSpeech: false);

    private static MicNoiseGateAdvice GateFlagged() =>
        MicNoiseGateAdvisor.Advise(gateEnabled: true, backgroundNoiseWhenIdle: false, gateClippingQuietSpeech: true);

    private static MicCompressorAdvice CompressorOk() =>
        MicCompressorAdvisor.Advise(compressorEnabled: true, loudnessInconsistent: false, overCompressedPumping: false);

    private static MicCompressorAdvice CompressorFlagged() =>
        MicCompressorAdvisor.Advise(compressorEnabled: true, loudnessInconsistent: false, overCompressedPumping: true);

    private static MicLimiterAdvice LimiterOk() =>
        MicLimiterAdvisor.Advise(limiterEnabled: true, peaksClipping: false, limiterSquashingNormalSpeech: false);

    private static MicLimiterAdvice LimiterFlagged() =>
        MicLimiterAdvisor.Advise(limiterEnabled: true, peaksClipping: false, limiterSquashingNormalSpeech: true);

    [Fact]
    public void Chain_well_tuned_when_nothing_flagged()
    {
        var r = MicFilterChainReport.Evaluate(SuppressionOk(), GateOk(), CompressorOk(), LimiterOk());
        Assert.Equal(MicFilterChainReadiness.ChainWellTuned, r.Readiness);
        Assert.Equal(0, r.FlaggedFilterCount);
    }

    [Fact]
    public void Suppression_has_highest_priority_in_chain_order()
    {
        var suppression = SuppressionFlagged();
        var r = MicFilterChainReport.Evaluate(suppression, GateFlagged(), CompressorFlagged(), LimiterFlagged());
        Assert.Equal(MicFilterChainReadiness.FiltersToAdjust, r.Readiness);
        Assert.Equal(4, r.FlaggedFilterCount);
        Assert.Equal(suppression.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Gate_used_when_suppression_ok()
    {
        var gate = GateFlagged();
        var r = MicFilterChainReport.Evaluate(SuppressionOk(), gate, CompressorFlagged(), LimiterFlagged());
        Assert.Equal(3, r.FlaggedFilterCount);
        Assert.Equal(gate.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Compressor_used_when_suppression_and_gate_ok()
    {
        var compressor = CompressorFlagged();
        var r = MicFilterChainReport.Evaluate(SuppressionOk(), GateOk(), compressor, LimiterFlagged());
        Assert.Equal(2, r.FlaggedFilterCount);
        Assert.Equal(compressor.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Limiter_used_when_all_earlier_filters_ok()
    {
        var limiter = LimiterFlagged();
        var r = MicFilterChainReport.Evaluate(SuppressionOk(), GateOk(), CompressorOk(), limiter);
        Assert.Equal(1, r.FlaggedFilterCount);
        Assert.Equal(limiter.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => MicFilterChainReport.Evaluate(null!, GateOk(), CompressorOk(), LimiterOk()));
        Assert.Throws<ArgumentNullException>(() => MicFilterChainReport.Evaluate(SuppressionOk(), null!, CompressorOk(), LimiterOk()));
        Assert.Throws<ArgumentNullException>(() => MicFilterChainReport.Evaluate(SuppressionOk(), GateOk(), null!, LimiterOk()));
        Assert.Throws<ArgumentNullException>(() => MicFilterChainReport.Evaluate(SuppressionOk(), GateOk(), CompressorOk(), null!));
    }

    [Fact]
    public void Never_promises_fps_on_step_or_summary()
    {
        var sups = new[] { SuppressionOk(), SuppressionFlagged() };
        var gates = new[] { GateOk(), GateFlagged() };
        var comps = new[] { CompressorOk(), CompressorFlagged() };
        var lims = new[] { LimiterOk(), LimiterFlagged() };
        foreach (var s in sups)
            foreach (var g in gates)
                foreach (var c in comps)
                    foreach (var l in lims)
                    {
                        var r = MicFilterChainReport.Evaluate(s, g, c, l);
                        Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"Étape : « {r.PrimaryStep} »");
                        Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Résumé : « {r.Summary} »");
                    }
    }
}
