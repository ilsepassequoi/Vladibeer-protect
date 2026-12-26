using System;
using System.Linq;
using UltimatePcOptimizer.Core.Backup;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GameProfileScopeTests
{
    private static BackupEntry Entry(string ruleId, DateTimeOffset at) =>
        new("key:" + ruleId, ruleId, PriorValue: null, AppliedValue: "v", at, Guid.NewGuid());

    private static Recommendation Rec(string ruleId) => new()
    {
        RuleId = ruleId, Title = ruleId, Explanation = "e", ExpectedEffect = "f", RollbackPlan = "r"
    };

    [Theory]
    [InlineData("GAME.PROFILE.FSO.fortnite", "fortnite", true)]
    [InlineData("GAME.PROFILE.FSO.valorant", "fortnite", false)]
    [InlineData("WIN.GAME_MODE", "fortnite", false)]       // not a profile rule
    [InlineData("GAME.PROFILE.FSO.fortnite", "", false)]   // empty game id never matches
    [InlineData("GAME.PROFILE.FSO.overwar", "war", false)] // suffix without a dot boundary
    public void BelongsToGame_respects_namespace_and_dot_boundary(string ruleId, string gameId, bool expected)
    {
        Assert.Equal(expected, GameProfileScope.BelongsToGame(ruleId, gameId));
    }

    [Fact]
    public void BackupsForGame_returns_only_that_game_newest_first()
    {
        var now = DateTimeOffset.UtcNow;
        var entries = new[]
        {
            Entry("GAME.PROFILE.FSO.fortnite", now.AddMinutes(-10)),
            Entry("GAME.PROFILE.FSO.fortnite", now.AddMinutes(-1)),
            Entry("GAME.PROFILE.FSO.valorant", now),
        };

        var fortnite = GameProfileScope.BackupsForGame(entries, "fortnite");

        Assert.Equal(2, fortnite.Count);
        Assert.True(fortnite[0].CapturedAt > fortnite[1].CapturedAt); // newest first
        Assert.All(fortnite, e => Assert.EndsWith(".fortnite", e.RuleId));
    }

    [Fact]
    public void RecommendationsForGame_filters_by_game()
    {
        var recs = new[]
        {
            Rec("GAME.PROFILE.FSO.cs2"),
            Rec("GAME.PROFILE.FSO.valorant"),
            Rec("WIN.VISUAL_FX"),
        };

        var cs2 = GameProfileScope.RecommendationsForGame(recs, "cs2");

        Assert.Single(cs2);
        Assert.Equal("GAME.PROFILE.FSO.cs2", cs2[0].RuleId);
    }

    [Fact]
    public void GamesWithBackups_lists_only_games_that_have_entries()
    {
        var detected = new[]
        {
            new GameInfo("fortnite", "Fortnite", null, "test"),
            new GameInfo("valorant", "VALORANT", null, "test"),
            new GameInfo("cs2", "Counter-Strike 2", null, "test"),
        };
        var entries = new[]
        {
            Entry("GAME.PROFILE.FSO.fortnite", DateTimeOffset.UtcNow),
            Entry("GAME.PROFILE.FSO.cs2", DateTimeOffset.UtcNow),
        };

        var restorable = GameProfileScope.GamesWithBackups(detected, entries);

        Assert.Equal(2, restorable.Count);
        Assert.Contains(restorable, g => g.Id == "fortnite");
        Assert.Contains(restorable, g => g.Id == "cs2");
        Assert.DoesNotContain(restorable, g => g.Id == "valorant"); // no backup for it
    }

    [Fact]
    public void No_entries_means_no_restorable_games()
    {
        var detected = new[] { new GameInfo("fortnite", "Fortnite", null, "test") };

        var restorable = GameProfileScope.GamesWithBackups(detected, Array.Empty<BackupEntry>());

        Assert.Empty(restorable);
    }
}
