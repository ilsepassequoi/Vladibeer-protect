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
