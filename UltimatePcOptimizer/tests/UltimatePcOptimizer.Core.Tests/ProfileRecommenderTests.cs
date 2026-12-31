using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ProfileRecommenderTests
{
    private static GameInfo Game(string id, string name) => new(id, name, null, "test");
    private static StreamingToolInfo Tool(string id, string name) => new(id, name, true, "test");

    private static HardwareInventory With(
        IReadOnlyList<GameInfo>? games = null,
        IReadOnlyList<StreamingToolInfo>? tools = null)
        => Build.Inventory() with
        {
            DetectedGames = games ?? Array.Empty<GameInfo>(),
            StreamingTools = tools ?? Array.Empty<StreamingToolInfo>(),
        };

    [Fact]
    public void Games_and_streaming_suggest_mixed()
    {
        var r = ProfileRecommender.Recommend(With(
            games: new[] { Game("fn", "Fortnite") },
            tools: new[] { Tool("obs", "OBS Studio") }));
        Assert.Equal(UsageScenario.Mixed, r.Suggested);
    }

    [Fact]
    public void Streaming_only_suggests_streaming()
    {
        var r = ProfileRecommender.Recommend(With(tools: new[] { Tool("obs", "OBS Studio") }));
        Assert.Equal(UsageScenario.Streaming, r.Suggested);
    }

    [Fact]
    public void Games_only_suggest_competitive()
    {
        var r = ProfileRecommender.Recommend(With(games: new[] { Game("val", "Valorant") }));
        Assert.Equal(UsageScenario.Competitive, r.Suggested);
    }

    [Fact]
    public void Nothing_detected_suggests_general()
    {
        var r = ProfileRecommender.Recommend(With());
        Assert.Equal(UsageScenario.General, r.Suggested);
        Assert.Empty(r.Signals);
    }

    [Fact]
    public void Signals_name_detected_games()
    {
        var r = ProfileRecommender.Recommend(With(games: new[] { Game("fn", "Fortnite") }));
        Assert.Contains(r.Signals, s => s.Contains("Fortnite"));
    }

    [Fact]
    public void Signals_name_detected_streaming_tool()
    {
        var r = ProfileRecommender.Recommend(With(tools: new[] { Tool("obs", "OBS Studio") }));
        Assert.Contains(r.Signals, s => s.Contains("OBS Studio"));
    }

    [Fact]
    public void Game_names_are_capped_with_ellipsis()
    {
        var many = Enumerable.Range(1, ProfileRecommender.MaxNamesListed + 2)
            .Select(i => Game("g" + i, "Game" + i))
            .ToArray();
        var r = ProfileRecommender.Recommend(With(games: many));
        Assert.Contains(r.Signals, s => s.Contains("…"));
    }

    [Fact]
    public void Rationale_always_states_it_is_a_suggestion()
    {
        foreach (var r in new[]
        {
            ProfileRecommender.Recommend(With()),
            ProfileRecommender.Recommend(With(games: new[] { Game("fn", "Fortnite") })),
            ProfileRecommender.Recommend(With(tools: new[] { Tool("obs", "OBS Studio") })),
            ProfileRecommender.Recommend(With(
                games: new[] { Game("fn", "Fortnite") },
                tools: new[] { Tool("obs", "OBS Studio") })),
        })
        {
            Assert.Contains("suggestion", r.Rationale);
            Assert.Contains("jamais seule", r.Rationale);
        }
    }

    [Fact]
    public void Null_inventory_throws()
    {
        Assert.Throws<ArgumentNullException>(() => ProfileRecommender.Recommend(null!));
    }
}
