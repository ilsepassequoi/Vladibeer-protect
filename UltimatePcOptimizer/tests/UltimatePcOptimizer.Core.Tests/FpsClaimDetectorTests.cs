using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FpsClaimDetectorTests
{
    [Theory]
    [InlineData("120 FPS")]
    [InlineData("+30 fps")]
    [InlineData("+15 % fps")]
    [InlineData("30fps")]
    [InlineData("59,94 fps")]
    [InlineData("59.94 fps")]
    [InlineData("gagnez 40 fps de plus")]
    public void Detects_a_quantified_fps_claim(string text)
        => Assert.True(FpsClaimDetector.ContainsClaim(text));

    [Theory]
    [InlineData("ce n'est pas un gain de FPS")]
    [InlineData("n'augmente pas les FPS")]
    [InlineData("aucun nombre de FPS garanti")]
    [InlineData("limiter les FPS autour de 60")] // "FPS" precedes the number -> honest phrasing
    [InlineData("des frametimes plus réguliers")]
    [InlineData("100 Mbps full-duplex")]
    [InlineData("intervalle de 2 secondes")]
    public void Does_not_flag_honest_wording(string text)
        => Assert.False(FpsClaimDetector.ContainsClaim(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Null_or_empty_is_not_a_claim(string? text)
    {
        Assert.False(FpsClaimDetector.ContainsClaim(text));
        Assert.Null(FpsClaimDetector.FirstClaim(text));
        Assert.Empty(FpsClaimDetector.FindClaims(text));
    }

    [Fact]
    public void First_claim_returns_the_trimmed_fragment()
    {
        var frag = FpsClaimDetector.FirstClaim("on vise 120 fps en jeu");
        Assert.NotNull(frag);
        Assert.Contains("120", frag!);
        Assert.Contains("fps", frag!.ToLowerInvariant());
    }

    [Fact]
    public void Find_claims_returns_every_occurrence_in_order()
    {
        var claims = FpsClaimDetector.FindClaims("+10 fps puis 20 fps");
        Assert.Equal(2, claims.Count);
        Assert.Contains("10", claims[0]);
        Assert.Contains("20", claims[1]);
    }

    [Fact]
    public void Is_case_insensitive()
        => Assert.True(FpsClaimDetector.ContainsClaim("120 Fps"));

    [Fact]
    public void Pattern_constant_is_exposed_for_reuse()
        => Assert.False(string.IsNullOrWhiteSpace(FpsClaimDetector.Pattern));
}
