using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GameRenderModeTests
{
    private static HardwareInventory WithGames(params GameInfo[] games) =>
        Build.Inventory() with { DetectedGames = games };

    private static GameInfo Game(string id, string name) => new(id, name, null, "test");

    [Fact]
    public void Skips_for_general_scenario()
    {
        var r = new GameRenderModeRule().Evaluate(
            new RuleContext(WithGames(Game("cs2", "Counter-Strike 2")), UsageScenario.General));
        Assert.False(r.Applicable);
    }

    [Fact]
    public void Skips_when_no_game_detected()
    {
        var r = new GameRenderModeRule().Evaluate(
            new RuleContext(Build.Inventory(), UsageScenario.Competitive));
        Assert.False(r.Applicable);
    }

    [Fact]
    public void Advises_exclusive_fullscreen_as_guided_recommendation()
    {
        var r = new GameRenderModeRule().Evaluate(
            new RuleContext(WithGames(Game("cs2", "Counter-Strike 2")), UsageScenario.Competitive));

        Assert.True(r.Applicable);
        Assert.NotNull(r.Recommendation);
        Assert.Null(r.Recommendation!.Change);              // guided only, never automated
        Assert.Equal(RiskLevel.None, r.Recommendation.Risk);
        Assert.Equal("GAME.RENDER_MODE_ADVICE", r.Recommendation.RuleId);
        Assert.Contains("plein écran exclusif", r.Recommendation.Explanation);
        Assert.Contains("anti-triche", r.Recommendation.Explanation); // fiche 68 guarantee
    }

    [Fact]
    public void Lists_detected_game_names_in_evidence()
    {
        var r = new GameRenderModeRule().Evaluate(
            new RuleContext(WithGames(Game("cs2", "Counter-Strike 2"), Game("valorant", "VALORANT")),
                UsageScenario.Mixed));

        Assert.True(r.Applicable);
        Assert.Contains("Counter-Strike 2", r.Recommendation!.EvidenceSources[0]);
        Assert.Contains("VALORANT", r.Recommendation.EvidenceSources[0]);
    }

    [Fact]
    public void Caps_the_listed_names_and_adds_ellipsis()
    {
        var many = new[]
        {
            Game("a", "Alpha"), Game("b", "Bravo"), Game("c", "Charlie"), Game("d", "Delta"),
        };
        var r = new GameRenderModeRule().Evaluate(new RuleContext(WithGames(many), UsageScenario.Competitive));

        Assert.True(r.Applicable);
        Assert.Contains("…", r.Recommendation!.Explanation);       // more than 3 → ellipsis
        Assert.DoesNotContain("Delta", r.Recommendation.Explanation); // 4th name not listed
    }
}
