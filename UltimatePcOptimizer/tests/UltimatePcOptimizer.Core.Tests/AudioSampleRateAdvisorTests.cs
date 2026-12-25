using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AudioSampleRateAdvisorTests
{
    private static readonly UsageScenario[] Scenarios =
    {
        UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed
    };

    private static AudioEndpointFormat Out(int hz) => new("Casque", AudioEndpointRole.Output, hz);
    private static AudioEndpointFormat Mic(int hz) => new("Micro", AudioEndpointRole.CaptureMicrophone, hz);
    private static AudioEndpointFormat Desk(int hz) => new("Bureau", AudioEndpointRole.CaptureDesktop, hz);

    [Fact]
    public void Null_list_is_unknown()
    {
        var a = AudioSampleRateAdvisor.Advise(null, UsageScenario.Streaming);
        Assert.Equal(SampleRateVerdict.Unknown, a.Verdict);
        Assert.Empty(a.DistinctRatesHz);
        Assert.Null(a.SuggestedRateHz);
        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
    }

    [Fact]
    public void Empty_list_is_unknown()
    {
        var a = AudioSampleRateAdvisor.Advise(Array.Empty<AudioEndpointFormat>(), UsageScenario.General);
        Assert.Equal(SampleRateVerdict.Unknown, a.Verdict);
    }

    [Fact]
    public void Endpoints_with_non_positive_rate_are_ignored_entirely()
    {
        // Les deux fréquences sont illisibles → rien de connu → Unknown.
        var a = AudioSampleRateAdvisor.Advise(new[] { Out(0), Mic(-1) }, UsageScenario.Streaming);
        Assert.Equal(SampleRateVerdict.Unknown, a.Verdict);
        Assert.Empty(a.DistinctRatesHz);
    }

    [Fact]
    public void Single_endpoint_at_48k_general_needs_nothing()
    {
        var a = AudioSampleRateAdvisor.Advise(new[] { Out(48_000) }, UsageScenario.General);
        Assert.Equal(SampleRateVerdict.SingleEndpoint, a.Verdict);
        Assert.Equal(new[] { 48_000 }, a.DistinctRatesHz);
        Assert.Null(a.SuggestedRateHz);
        Assert.Contains("Aucune action requise", a.Advice);
    }

    [Fact]
    public void Single_endpoint_at_44k_streaming_suggests_48k_optionally()
    {
        var a = AudioSampleRateAdvisor.Advise(new[] { Out(44_100) }, UsageScenario.Streaming);
        Assert.Equal(SampleRateVerdict.SingleEndpoint, a.Verdict);
        Assert.Equal(48_000, a.SuggestedRateHz);
        Assert.Contains("48 kHz", a.Advice);
        Assert.Contains("Facultatif", a.Advice);
        Assert.Contains("pas de performance", a.Advice);
    }

    [Fact]
    public void Single_endpoint_at_44k_general_does_not_nag()
    {
        var a = AudioSampleRateAdvisor.Advise(new[] { Out(44_100) }, UsageScenario.General);
        Assert.Equal(SampleRateVerdict.SingleEndpoint, a.Verdict);
        Assert.Null(a.SuggestedRateHz);
    }

    [Fact]
    public void Two_endpoints_same_rate_is_consistent_no_suggestion()
    {
        var a = AudioSampleRateAdvisor.Advise(new[] { Out(48_000), Mic(48_000) }, UsageScenario.General);
        Assert.Equal(SampleRateVerdict.Consistent, a.Verdict);
        Assert.Equal(new[] { 48_000 }, a.DistinctRatesHz);
        Assert.Null(a.SuggestedRateHz);
        Assert.Contains("Rien à changer", a.Advice);
    }

    [Fact]
    public void Consistent_but_not_48k_only_nudges_for_streaming()
    {
        var streaming = AudioSampleRateAdvisor.Advise(new[] { Out(44_100), Mic(44_100), Desk(44_100) },
            UsageScenario.Streaming);
        Assert.Equal(SampleRateVerdict.Consistent, streaming.Verdict);
        Assert.Equal(48_000, streaming.SuggestedRateHz);
        Assert.Contains("Facultatif", streaming.Advice);

        var general = AudioSampleRateAdvisor.Advise(new[] { Out(44_100), Mic(44_100), Desk(44_100) },
            UsageScenario.General);
        Assert.Equal(SampleRateVerdict.Consistent, general.Verdict);
        Assert.Null(general.SuggestedRateHz);
    }

    [Fact]
    public void Divergent_rates_recommend_alignment_to_48k()
    {
        var a = AudioSampleRateAdvisor.Advise(new[] { Out(44_100), Mic(48_000) }, UsageScenario.General);
        Assert.Equal(SampleRateVerdict.AlignRecommended, a.Verdict);
        Assert.Equal(48_000, a.SuggestedRateHz);
        Assert.Contains("rééchantillonn", a.Advice);
    }

    [Fact]
    public void Divergent_rates_streaming_mentions_obs_alignment()
    {
        var a = AudioSampleRateAdvisor.Advise(new[] { Mic(44_100), Desk(96_000) }, UsageScenario.Streaming);
        Assert.Equal(SampleRateVerdict.AlignRecommended, a.Verdict);
        Assert.Contains("OBS", a.Advice);
        Assert.Contains("48 kHz", a.Advice);
    }

    [Fact]
    public void Distinct_rates_are_deduplicated_and_sorted_ascending()
    {
        var a = AudioSampleRateAdvisor.Advise(
            new[] { Out(48_000), Mic(44_100), Desk(48_000) }, UsageScenario.Competitive);
        Assert.Equal(SampleRateVerdict.AlignRecommended, a.Verdict);
        Assert.Equal(new[] { 44_100, 48_000 }, a.DistinctRatesHz);
    }

    [Fact]
    public void Unreadable_endpoint_does_not_block_comparison_of_the_readable_ones()
    {
        var a = AudioSampleRateAdvisor.Advise(
            new[] { Out(44_100), Mic(0), Desk(48_000) }, UsageScenario.Mixed);
        Assert.Equal(SampleRateVerdict.AlignRecommended, a.Verdict);
        Assert.Equal(new[] { 44_100, 48_000 }, a.DistinctRatesHz);
    }

    [Fact]
    public void Khz_formatting_uses_french_comma_for_44100()
    {
        var a = AudioSampleRateAdvisor.Advise(new[] { Out(44_100), Mic(48_000) }, UsageScenario.General);
        Assert.Contains("44,1 kHz", a.Advice);
        Assert.Contains("48 kHz", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_scenarios_and_states()
    {
        var sets = new List<AudioEndpointFormat[]>
        {
            Array.Empty<AudioEndpointFormat>(),
            new[] { Out(0) },
            new[] { Out(48_000) },
            new[] { Out(44_100) },
            new[] { Out(48_000), Mic(48_000) },
            new[] { Out(44_100), Mic(44_100), Desk(44_100) },
            new[] { Out(44_100), Mic(48_000) },
            new[] { Mic(44_100), Desk(96_000), Out(192_000) }
        };

        foreach (var s in Scenarios)
            foreach (var set in sets)
            {
                var advice = AudioSampleRateAdvisor.Advise(set, s).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
