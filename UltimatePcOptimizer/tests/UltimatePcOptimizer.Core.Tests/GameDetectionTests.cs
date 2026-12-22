using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GameDetectionTests
{
    private static SoftwareEntry Soft(string name) =>
        new(name, null, null, @"C:\Games\" + name, null, SoftwareCategory.Game);

    [Fact]
    public void Detects_fortnite_by_software_name()
    {
        var games = GameMatcher.Match(new[] { Soft("Fortnite") }, Array.Empty<string>());
        Assert.Contains(games, g => g.Id == "fortnite");
    }

    [Fact]
    public void Detects_valorant_by_executable_path()
    {
        var games = GameMatcher.Match(
            Array.Empty<SoftwareEntry>(),
            new[] { @"C:\Riot Games\VALORANT\live\VALORANT.exe" });
        Assert.Contains(games, g => g.Id == "valorant");
        Assert.Contains(games, g => g.DetectedVia.Contains("VALORANT.exe"));
    }

    [Fact]
    public void No_false_positive_on_unrelated_software()
    {
        var games = GameMatcher.Match(new[] { Soft("Notepad++"), Soft("7-Zip") }, Array.Empty<string>());
        Assert.Empty(games);
    }

    [Fact]
    public void Does_not_duplicate_when_both_name_and_exe_match()
    {
        var games = GameMatcher.Match(
            new[] { Soft("Fortnite") },
            new[] { @"C:\Epic\FortniteClient-Win64-Shipping.exe" });
        Assert.Single(games, g => g.Id == "fortnite");
    }

    [Fact]
    public void Rule_reports_detected_games_as_informational()
    {
        var inv = Build.Inventory() with
        {
            DetectedGames = new[] { new GameInfo("fortnite", "Fortnite", null, "test") }
        };
        var r = new GameDetectionRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive));
        Assert.True(r.Applicable);
        Assert.Equal(FindingStatus.Normal, r.Finding!.Status);
    }

    [Fact]
    public void Rule_skips_when_no_games()
    {
        var r = new GameDetectionRule().Evaluate(new RuleContext(Build.Inventory(), UsageScenario.Competitive));
        Assert.False(r.Applicable);
    }
}

public class GameProfileTests
{
    private static HardwareInventory WithGame(string? exe) => Build.Inventory() with
    {
        DetectedGames = new[] { new GameInfo("fortnite", "Fortnite", null, "test", ExecutablePath: exe) }
    };

    [Fact]
    public void Proposes_fso_disable_per_game_with_exe_for_competitive()
    {
        var inv = WithGame(@"C:\Epic\FortniteClient-Win64-Shipping.exe");
        var r = new GameProfileRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive));

        Assert.True(r.Applicable);
        var rec = Assert.Single(r.ExtraRecommendations);
        Assert.NotNull(rec.Change);
        // Target uses the '|' separator so the exe path (with backslashes) is the value name.
        Assert.Contains("|C:\\Epic\\FortniteClient-Win64-Shipping.exe", rec.Change!.Target);
        Assert.Equal(GameProfileRule.DisableFsoValue, rec.Change.DesiredValue);
        Assert.False(rec.RequiresElevation);
    }

    [Fact]
    public void Skips_for_general_scenario()
    {
        var inv = WithGame(@"C:\Epic\FortniteClient-Win64-Shipping.exe");
        Assert.False(new GameProfileRule().Evaluate(new RuleContext(inv, UsageScenario.General)).Applicable);
    }

    [Fact]
    public void Skips_when_game_has_no_executable()
    {
        Assert.False(new GameProfileRule().Evaluate(new RuleContext(WithGame(null), UsageScenario.Competitive)).Applicable);
    }

    [Fact]
    public void Engine_collects_extra_recommendations()
    {
        var inv = Build.Inventory() with
        {
            DetectedGames = new[]
            {
                new GameInfo("fortnite", "Fortnite", null, "t", ExecutablePath: @"C:\a\Fortnite.exe"),
                new GameInfo("valorant", "VALORANT", null, "t", ExecutablePath: @"C:\b\VALORANT.exe"),
            }
        };
        var engine = new RuleEngine(new IOptimizationRule[] { new GameProfileRule() });
        var eval = engine.Evaluate(new RuleContext(inv, UsageScenario.Competitive));
        Assert.Equal(2, eval.Recommendations.Count);
    }
}
