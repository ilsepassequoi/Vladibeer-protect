using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StorageMediaTests
{
    private static StorageDevice Disk(string model, SourcedValue<string> mediaType) => new()
    {
        Model = Build.Val(model),
        CapacityBytes = Build.Val(1024L * 1024 * 1024 * 1024),
        MediaType = mediaType,
        SmartStatus = Build.Missing<string>(),
        TrimEnabled = Build.Missing<bool>(),
    };

    private static HardwareInventory Inventory(StorageDevice[] disks, bool withGame)
    {
        var inv = Build.Inventory(storage: disks);
        return withGame
            ? inv with { DetectedGames = new[] { new GameInfo("cs2", "Counter-Strike 2", @"D:\Games\cs2", "test") } }
            : inv;
    }

    [Fact]
    public void Advises_moving_to_ssd_when_both_hdd_and_ssd_present()
    {
        var inv = Inventory(new[]
        {
            Disk("Seagate Barracuda", Build.Val("HDD")),
            Disk("Samsung 990", Build.Val("NVMe")),
        }, withGame: true);

        var r = new StorageMediaRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive));

        Assert.True(r.Applicable);
        Assert.Null(r.Recommendation!.Change);                 // guided only
        Assert.Equal(RiskLevel.None, r.Recommendation.Risk);
        Assert.Contains("SSD", r.Recommendation.Title);
        Assert.DoesNotContain("FPS soutenu", r.Recommendation.Title); // honesty lives in ExpectedEffect
        Assert.Contains("Pas de gain de FPS soutenu", r.Recommendation.ExpectedEffect);
    }

    [Fact]
    public void Suggests_getting_an_ssd_when_only_hdd_present()
    {
        var inv = Inventory(new[] { Disk("WD Blue", Build.Val("Hard Disk")) }, withGame: true);

        var r = new StorageMediaRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive));

        Assert.True(r.Applicable);
        Assert.Contains("Envisager un SSD", r.Recommendation!.Title);
    }

    [Fact]
    public void Skips_when_no_hdd()
    {
        var inv = Inventory(new[] { Disk("Samsung 990", Build.Val("NVMe")) }, withGame: true);
        Assert.False(new StorageMediaRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive)).Applicable);
    }

    [Fact]
    public void Skips_when_no_game_detected()
    {
        var inv = Inventory(new[] { Disk("Seagate", Build.Val("HDD")) }, withGame: false);
        Assert.False(new StorageMediaRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive)).Applicable);
    }

    [Fact]
    public void Skips_when_media_type_unknown()
    {
        var inv = Inventory(new[] { Disk("Mystère", Build.Val("Unknown")) }, withGame: true);
        Assert.False(new StorageMediaRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive)).Applicable);
    }

    [Fact]
    public void Skips_when_media_type_missing()
    {
        var inv = Inventory(new[] { Disk("Sans type", Build.Missing<string>()) }, withGame: true);
        Assert.False(new StorageMediaRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive)).Applicable);
    }
}
