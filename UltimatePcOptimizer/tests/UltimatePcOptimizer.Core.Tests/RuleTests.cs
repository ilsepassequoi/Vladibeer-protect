using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RuleTests
{
    [Fact]
    public void GameMode_is_not_proposed_for_general_scenario()
    {
        var result = new GameModeRule().Evaluate(
            new RuleContext(Build.Inventory(), UsageScenario.General));
        Assert.False(result.Applicable);
    }

    [Fact]
    public void GameMode_proposes_reversible_change_for_competitive()
    {
        var result = new GameModeRule().Evaluate(
            new RuleContext(Build.Inventory(), UsageScenario.Competitive));

        Assert.True(result.Applicable);
        Assert.NotNull(result.Recommendation);
        Assert.NotNull(result.Recommendation!.Change);
        Assert.False(string.IsNullOrWhiteSpace(result.Recommendation.RollbackPlan));
        Assert.Equal(GameModeRule.RegistryTarget, result.Recommendation.Change!.BackupKey);
    }

    [Fact]
    public void DisplayRefresh_flags_panel_running_below_capability()
    {
        var display = new DisplayInfo
        {
            Name = Build.Val("Gaming 240Hz"),
            WidthPx = Build.Val(1920),
            HeightPx = Build.Val(1080),
            ActiveRefreshHz = Build.Val(60),
            MaxSupportedRefreshHz = Build.Val(240),
        };
        var result = new DisplayRefreshRule().Evaluate(
            new RuleContext(Build.Inventory(displays: new[] { display }), UsageScenario.Competitive));

        Assert.True(result.Applicable);
        Assert.Equal(FindingStatus.Confirmed, result.Finding!.Status);
        // fiche 23: no forced mode change -> guided only.
        Assert.Null(result.Recommendation!.Change);
    }

    [Fact]
    public void DisplayRefresh_silent_when_at_capability()
    {
        var display = new DisplayInfo
        {
            Name = Build.Val("Monitor"),
            WidthPx = Build.Val(2560),
            HeightPx = Build.Val(1440),
            ActiveRefreshHz = Build.Val(144),
            MaxSupportedRefreshHz = Build.Val(144),
        };
        var result = new DisplayRefreshRule().Evaluate(
            new RuleContext(Build.Inventory(displays: new[] { display }), UsageScenario.Competitive));
        Assert.False(result.Applicable);
    }

    [Fact]
    public void MemoryPressure_flags_low_available_memory()
    {
        var mem = new MemoryInfo
        {
            TotalBytes = Build.Val(16L * 1024 * 1024 * 1024),
            AvailableBytes = Build.Val(1L * 1024 * 1024 * 1024), // ~6% free
            CommittedBytes = Build.Missing<long>(),
            ConfiguredSpeedMts = Build.Missing<int>(),
            ModuleCount = Build.Val(2),
        };
        var result = new MemoryPressureRule().Evaluate(
            new RuleContext(Build.Inventory(memory: mem), UsageScenario.General));
        Assert.True(result.Applicable);
        Assert.Equal(FindingCategory.Bottleneck, result.Finding!.Category);
    }

    [Fact]
    public void SmartHealth_flags_non_ok_status()
    {
        var disk = new StorageDevice
        {
            Model = Build.Val("Old SSD"),
            CapacityBytes = Build.Val(512L * 1024 * 1024 * 1024),
            MediaType = Build.Val("SSD"),
            SmartStatus = Build.Val("Pred Fail"),
            TrimEnabled = Build.Missing<bool>(),
        };
        var result = new SmartHealthRule().Evaluate(
            new RuleContext(Build.Inventory(storage: new[] { disk }), UsageScenario.General));
        Assert.True(result.Applicable);
        Assert.Equal(FindingStatus.Confirmed, result.Finding!.Status);
    }

    [Fact]
    public async Task AuditService_runs_readonly_and_produces_report()
    {
        var engine = new RuleEngine(RuleCatalog.Default());
        var audit = new AuditService(new FakeInventoryProvider(Build.Inventory()), engine);
        var report = await audit.RunAsync(UsageScenario.Competitive);

        Assert.NotEqual(Guid.Empty, report.AuditId);
        // GameMode should produce a recommendation for the competitive scenario.
        Assert.Contains(report.Recommendations, r => r.RuleId == "WIN.GAME_MODE");
    }
}
