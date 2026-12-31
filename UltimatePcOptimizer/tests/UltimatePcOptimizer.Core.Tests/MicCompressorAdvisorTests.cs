using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MicCompressorAdvisorTests
{
    [Fact]
    public void Over_compressed_is_eased()
    {
        var a = MicCompressorAdvisor.Advise(compressorEnabled: true, loudnessInconsistent: false, overCompressedPumping: true);
        Assert.Equal(MicCompressorVerdict.EaseCompressionTooAggressive, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Pumping_takes_priority_over_inconsistency()
    {
        var a = MicCompressorAdvisor.Advise(compressorEnabled: true, loudnessInconsistent: true, overCompressedPumping: true);
        Assert.Equal(MicCompressorVerdict.EaseCompressionTooAggressive, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_but_still_inconsistent_increases_compression()
    {
        var a = MicCompressorAdvisor.Advise(compressorEnabled: true, loudnessInconsistent: true, overCompressedPumping: false);
        Assert.Equal(MicCompressorVerdict.IncreaseCompressionStillInconsistent, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Well_set_compressor_is_kept()
    {
        var a = MicCompressorAdvisor.Advise(compressorEnabled: true, loudnessInconsistent: false, overCompressedPumping: false);
        Assert.Equal(MicCompressorVerdict.CompressorWellSet, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void No_compressor_with_inconsistent_voice_suggests_one()
    {
        var a = MicCompressorAdvisor.Advise(compressorEnabled: false, loudnessInconsistent: true, overCompressedPumping: false);
        Assert.Equal(MicCompressorVerdict.ConsiderCompressorForConsistency, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void No_compressor_steady_voice_needs_none()
    {
        var a = MicCompressorAdvisor.Advise(compressorEnabled: false, loudnessInconsistent: false, overCompressedPumping: false);
        Assert.Equal(MicCompressorVerdict.NoCompressorNeeded, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Pumping_flag_ignored_when_compressor_disabled()
    {
        var a = MicCompressorAdvisor.Advise(compressorEnabled: false, loudnessInconsistent: false, overCompressedPumping: true);
        Assert.Equal(MicCompressorVerdict.NoCompressorNeeded, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_matches_expected_and_never_promises_fps()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var inconsistent in new[] { true, false })
                foreach (var pumping in new[] { true, false })
                {
                    var a = MicCompressorAdvisor.Advise(enabled, inconsistent, pumping);
                    bool expectChange = enabled ? (pumping || inconsistent) : inconsistent;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
