using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AudioReadinessReportTests
{
    private static readonly UsageScenario[] Scenarios =
    {
        UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed
    };

    private static IReadOnlyList<AudioEndpointFormat> SameRate() => new[]
    {
        new AudioEndpointFormat("Casque", AudioEndpointRole.Output, 48000),
        new AudioEndpointFormat("Micro", AudioEndpointRole.CaptureMicrophone, 48000)
    };

    private static IReadOnlyList<AudioEndpointFormat> DifferingRates() => new[]
    {
        new AudioEndpointFormat("Casque", AudioEndpointRole.Output, 48000),
        new AudioEndpointFormat("Micro", AudioEndpointRole.CaptureMicrophone, 44100)
    };

    private static AudioExclusiveAdvice Exclusive(bool allowed, UsageScenario s)
        => AudioExclusiveModeAdvisor.Advise(allowed, s);

    private static SampleRateAdvice SampleRate(IReadOnlyList<AudioEndpointFormat>? e, UsageScenario s)
        => AudioSampleRateAdvisor.Advise(e, s);

    private static SpatialAudioAdvice Spatial(bool headphones, SpatialAudioMode m, UsageScenario s)
        => SpatialAudioAdvisor.Advise(headphones, m, s);

    [Fact]
    public void All_green_is_ready()
    {
        var r = AudioReadinessReport.Evaluate(
            Exclusive(false, UsageScenario.Streaming),
            SampleRate(SameRate(), UsageScenario.Streaming),
            Spatial(true, SpatialAudioMode.Off, UsageScenario.Streaming),
            UsageScenario.Streaming);
        Assert.Equal(AudioReadiness.Ready, r.Readiness);
        Assert.Contains("Rien d'essentiel", r.PrimaryStep);
    }

    [Fact]
    public void Sample_rate_mismatch_needs_fix_and_drives_the_step()
    {
        var sr = SampleRate(DifferingRates(), UsageScenario.Streaming);
        var r = AudioReadinessReport.Evaluate(
            Exclusive(false, UsageScenario.Streaming), sr,
            Spatial(true, SpatialAudioMode.Off, UsageScenario.Streaming),
            UsageScenario.Streaming);
        Assert.Equal(AudioReadiness.NeedsFix, r.Readiness);
        Assert.Equal(SampleRateVerdict.AlignRecommended, r.SampleRateVerdict);
        Assert.Equal(sr.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Exclusive_mixing_at_risk_needs_fix_when_rates_are_fine()
    {
        var ex = Exclusive(true, UsageScenario.Streaming); // MixingAtRisk
        var r = AudioReadinessReport.Evaluate(
            ex, SampleRate(SameRate(), UsageScenario.Streaming),
            Spatial(true, SpatialAudioMode.Off, UsageScenario.Streaming),
            UsageScenario.Streaming);
        Assert.Equal(AudioReadiness.NeedsFix, r.Readiness);
        Assert.Equal(AudioExclusiveVerdict.MixingAtRisk, r.ExclusiveVerdict);
        Assert.Equal(ex.Advice, r.PrimaryStep);
    }

    [Fact]
    public void When_both_rank_two_the_sample_rate_step_wins()
    {
        var sr = SampleRate(DifferingRates(), UsageScenario.Streaming);
        var r = AudioReadinessReport.Evaluate(
            Exclusive(true, UsageScenario.Streaming), sr,
            Spatial(true, SpatialAudioMode.Off, UsageScenario.Streaming),
            UsageScenario.Streaming);
        Assert.Equal(AudioReadiness.NeedsFix, r.Readiness);
        Assert.Equal(sr.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Spatial_on_speakers_is_only_a_usable_cleanup()
    {
        var sp = Spatial(false, SpatialAudioMode.WindowsSonic, UsageScenario.General);
        var r = AudioReadinessReport.Evaluate(
            Exclusive(false, UsageScenario.General),
            SampleRate(SameRate(), UsageScenario.General), sp,
            UsageScenario.General);
        Assert.Equal(AudioReadiness.Usable, r.Readiness);
        Assert.Equal(sp.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Unknown_sample_rate_does_not_penalize_readiness()
    {
        var r = AudioReadinessReport.Evaluate(
            Exclusive(false, UsageScenario.Streaming),
            SampleRate(null, UsageScenario.Streaming), // Unknown
            Spatial(true, SpatialAudioMode.Off, UsageScenario.Streaming),
            UsageScenario.Streaming);
        Assert.Equal(SampleRateVerdict.Unknown, r.SampleRateVerdict);
        Assert.Equal(AudioReadiness.Ready, r.Readiness);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        var ex = Exclusive(false, UsageScenario.General);
        var sr = SampleRate(SameRate(), UsageScenario.General);
        var sp = Spatial(true, SpatialAudioMode.Off, UsageScenario.General);
        Assert.Throws<ArgumentNullException>(() => AudioReadinessReport.Evaluate(null!, sr, sp, UsageScenario.General));
        Assert.Throws<ArgumentNullException>(() => AudioReadinessReport.Evaluate(ex, null!, sp, UsageScenario.General));
        Assert.Throws<ArgumentNullException>(() => AudioReadinessReport.Evaluate(ex, sr, null!, UsageScenario.General));
    }

    [Fact]
    public void Never_promises_fps_across_a_representative_matrix()
    {
        foreach (var allowed in new[] { true, false })
            foreach (var endpoints in new[] { null, SameRate(), DifferingRates() })
                foreach (var headphones in new[] { true, false })
                    foreach (var mode in new[]
                             {
                                 SpatialAudioMode.Off, SpatialAudioMode.WindowsSonic,
                                 SpatialAudioMode.ThirdPartyVirtualizer
                             })
                        foreach (var s in Scenarios)
                        {
                            var r = AudioReadinessReport.Evaluate(
                                Exclusive(allowed, s), SampleRate(endpoints, s), Spatial(headphones, mode, s), s);
                            Assert.False(string.IsNullOrWhiteSpace(r.PrimaryStep));
                            Assert.False(string.IsNullOrWhiteSpace(r.Summary));
                            Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"FPS : « {r.PrimaryStep} »");
                            Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"FPS : « {r.Summary} »");
                        }
    }
}
