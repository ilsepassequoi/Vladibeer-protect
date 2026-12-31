using UltimatePcOptimizer.Core.Backup;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class BackupGroupingTests
{
    private static BackupEntry E(string ruleId, Guid session, int secondsAgo) =>
        new("HKCU\\X\\V", ruleId, "old", "new",
            DateTimeOffset.UnixEpoch.AddSeconds(-secondsAgo), session);

    [Fact]
    public void ByRulePrefix_filters()
    {
        var s = Guid.NewGuid();
        var entries = new[]
        {
            E("GAME.PROFILE.FSO.fortnite", s, 10),
            E("GAME.PROFILE.FSO.valorant", s, 5),
            E("WIN.GAME_MODE", s, 1),
        };
        var fsoAll = BackupGrouping.ByRulePrefix(entries, "GAME.PROFILE.FSO");
        Assert.Equal(2, fsoAll.Count);
        var fortnite = BackupGrouping.ByRulePrefix(entries, "GAME.PROFILE.FSO.fortnite");
        Assert.Single(fortnite);
    }

    [Fact]
    public void ForSession_filters_and_orders_newest_first()
    {
        var s1 = Guid.NewGuid();
        var s2 = Guid.NewGuid();
        var entries = new[]
        {
            E("A", s1, 30),
            E("B", s1, 10),  // newer
            E("C", s2, 5),
        };
        var session1 = BackupGrouping.ForSession(entries, s1);
        Assert.Equal(2, session1.Count);
        Assert.Equal("B", session1[0].RuleId); // newest first
    }

    [Fact]
    public void ByRule_groups()
    {
        var s = Guid.NewGuid();
        var groups = BackupGrouping.ByRule(new[] { E("A", s, 3), E("A", s, 1), E("B", s, 2) });
        Assert.Equal(2, groups.Count);
        Assert.Equal(2, groups.Single(g => g.Key == "A").Count());
    }
}
