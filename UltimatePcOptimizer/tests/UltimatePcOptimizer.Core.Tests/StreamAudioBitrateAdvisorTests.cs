using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamAudioBitrateAdvisorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-128)]
    public void Non_positive_bitrate_is_unknown(int kbps)
        => Assert.Equal(AudioBitrateVerdict.Unknown,
            StreamAudioBitrateAdvisor.Assess(kbps, AudioContentType.GameAndVoice).Verdict);

    [Theory]
    [InlineData(48, AudioBitrateVerdict.TooLow)]
    [InlineData(128, AudioBitrateVerdict.Good)]
    [InlineData(192, AudioBitrateVerdict.Generous)]
    [InlineData(256, AudioBitrateVerdict.Wasteful)]
    public void Voice_only_thresholds(int kbps, AudioBitrateVerdict expected)
        => Assert.Equal(expected, StreamAudioBitrateAdvisor.Assess(kbps, AudioContentType.VoiceOnly).Verdict);

    [Theory]
    [InlineData(64, AudioBitrateVerdict.TooLow)]
    [InlineData(160, AudioBitrateVerdict.Good)]
    [InlineData(256, AudioBitrateVerdict.Generous)]
    [InlineData(320, AudioBitrateVerdict.Wasteful)]
    public void Game_and_voice_thresholds(int kbps, AudioBitrateVerdict expected)
        => Assert.Equal(expected, StreamAudioBitrateAdvisor.Assess(kbps, AudioContentType.GameAndVoice).Verdict);

    [Theory]
    [InlineData(96, AudioBitrateVerdict.TooLow)]
    [InlineData(192, AudioBitrateVerdict.Good)]
    [InlineData(320, AudioBitrateVerdict.Generous)]
    [InlineData(384, AudioBitrateVerdict.Wasteful)]
    public void Music_focused_needs_more(int kbps, AudioBitrateVerdict expected)
        => Assert.Equal(expected, StreamAudioBitrateAdvisor.Assess(kbps, AudioContentType.MusicFocused).Verdict);

    [Fact]
    public void Same_bitrate_judged_differently_by_content()
    {
        // 120 kbps : bon pour la voix, mais insuffisant pour de la musique.
        Assert.Equal(AudioBitrateVerdict.Good, StreamAudioBitrateAdvisor.Assess(120, AudioContentType.VoiceOnly).Verdict);
        Assert.Equal(AudioBitrateVerdict.TooLow, StreamAudioBitrateAdvisor.Assess(120, AudioContentType.MusicFocused).Verdict);
    }

    [Fact]
    public void Guidance_mentions_the_shared_upload_budget()
    {
        var a = StreamAudioBitrateAdvisor.Assess(320, AudioContentType.VoiceOnly);
        Assert.Equal(AudioBitrateVerdict.Wasteful, a.Verdict);
        Assert.Contains("vidéo", a.Guidance);
    }

    [Theory]
    [InlineData(48, AudioContentType.VoiceOnly)]
    [InlineData(160, AudioContentType.GameAndVoice)]
    [InlineData(320, AudioContentType.MusicFocused)]
    public void Never_promises_fps(int kbps, AudioContentType content)
    {
        var a = StreamAudioBitrateAdvisor.Assess(kbps, content);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }

    [Fact]
    public void Reports_the_bitrate()
        => Assert.Equal(160, StreamAudioBitrateAdvisor.Assess(160, AudioContentType.GameAndVoice).Kbps);
}
