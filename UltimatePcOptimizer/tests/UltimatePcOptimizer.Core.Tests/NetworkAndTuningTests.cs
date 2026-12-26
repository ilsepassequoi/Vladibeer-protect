using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NetworkTests
{
    private static NetworkDiagnostics Diag(params PingResult[] pings) =>
        new(DateTimeOffset.UnixEpoch, "test", pings, Array.Empty<DnsResult>());

    [Fact]
    public void Clean_network_yields_no_findings()
    {
        var good = new PingResult("1.1.1.1", 10, 10, Enumerable.Repeat(15.0, 10).ToList());
        Assert.Empty(NetworkAuditService.BuildFindings(Diag(good)));
    }

    [Fact]
    public void Packet_loss_is_flagged()
    {
        var lossy = new PingResult("8.8.8.8", 10, 8, Enumerable.Repeat(20.0, 8).ToList());
        var findings = NetworkAuditService.BuildFindings(Diag(lossy));
        Assert.Contains(findings, f => f.Id.StartsWith("NET.LOSS"));
    }

    [Fact]
    public void High_jitter_is_flagged()
    {
        // Alternating RTTs → large mean consecutive difference.
        var rtts = new List<double> { 10, 60, 10, 60, 10, 60 };
        var jittery = new PingResult("1.1.1.1", 6, 6, rtts);
        Assert.True(jittery.JitterMs >= NetworkAuditService.HighJitterMs);
        Assert.Contains(NetworkAuditService.BuildFindings(Diag(jittery)), f => f.Id.StartsWith("NET.JITTER"));
    }

    [Fact]
    public void Unreachable_host_is_flagged()
    {
        var dead = new PingResult("1.1.1.1", 10, 0, new List<double>());
        Assert.Contains(NetworkAuditService.BuildFindings(Diag(dead)), f => f.Id.StartsWith("NET.UNREACHABLE"));
    }

    [Fact]
    public void Failed_dns_is_flagged()
    {
        var d = new NetworkDiagnostics(DateTimeOffset.UnixEpoch, "test",
            Array.Empty<PingResult>(),
            new[] { new DnsResult("example.com", false, 0, 0) });
        Assert.Contains(NetworkAuditService.BuildFindings(d), f => f.Id.StartsWith("NET.DNS.FAIL"));
    }

    [Fact]
    public async Task Service_runs_against_fake_probe()
    {
        var probe = new FakeNetworkProbe(
            pings: new[] { new PingResult("1.1.1.1", 5, 5, Enumerable.Repeat(12.0, 5).ToList()) });
        var svc = new NetworkAuditService(probe);
        var (diag, findings) = await svc.RunAsync(
            targets: new[] { new ProbeTarget("Test", "1.1.1.1") }, pingCount: 5);
        Assert.Single(diag.Pings);
        Assert.Empty(findings);
    }
}

public class TuningRuleTests
{
    [Fact]
    public void Hags_proposes_when_off_for_competitive()
    {
        var inv = Build.Inventory(tuning: new Dictionary<string, string?> { [TuningKeys.Hags] = "1" });
        var r = new HagsRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive));
        Assert.True(r.Applicable);
        Assert.True(r.Recommendation!.RequiresReboot);
        Assert.True(r.Recommendation.RequiresElevation);
        Assert.Equal("2", r.Recommendation.Change!.DesiredValue);
    }

    [Fact]
    public void Hags_skips_when_already_on()
    {
        var inv = Build.Inventory(tuning: new Dictionary<string, string?> { [TuningKeys.Hags] = "2" });
        Assert.False(new HagsRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive)).Applicable);
    }

    [Fact]
    public void GameMode_skips_when_already_enabled()
    {
        var inv = Build.Inventory(tuning: new Dictionary<string, string?> { [TuningKeys.GameMode] = "1" });
        Assert.False(new GameModeRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive)).Applicable);
    }

    [Fact]
    public void PowerPlan_proposes_when_not_high_performance()
    {
        var inv = Build.Inventory(tuning: new Dictionary<string, string?>
            { [TuningKeys.ActivePowerPlan] = TuningKeys.BalancedPlanGuid });
        var r = new PowerPlanRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive));
        Assert.True(r.Applicable);
        Assert.Equal(ChangeKind.PowerPlan, r.Recommendation!.Change!.Kind);
    }

    [Fact]
    public void PowerPlan_skips_when_already_high_performance()
    {
        var inv = Build.Inventory(tuning: new Dictionary<string, string?>
            { [TuningKeys.ActivePowerPlan] = TuningKeys.HighPerformancePlanGuid });
        Assert.False(new PowerPlanRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive)).Applicable);
    }

    [Fact]
    public void VisualEffects_proposes_for_competitive_when_not_performance()
    {
        var inv = Build.Inventory(tuning: new Dictionary<string, string?> { [TuningKeys.VisualFx] = "0" });
        Assert.True(new VisualEffectsRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive)).Applicable);
    }

    [Fact]
    public void StartupLoad_flags_many_entries()
    {
        var items = Enumerable.Range(0, 10)
            .Select(i => new StartupEntry($"App{i}", $"c:\\app{i}.exe", "HKCU\\Run", true))
            .ToList();
        var r = new StartupLoadRule().Evaluate(new RuleContext(Build.Inventory(startup: items), UsageScenario.General));
        Assert.True(r.Applicable);
        Assert.Null(r.Recommendation!.Change); // guided, never auto-disables
    }
}

public class ComparisonAndMonitoringTests
{
    private static AuditReport Report(Guid id, params string[] findingIds)
    {
        var findings = findingIds.Select(fid =>
            new AuditFinding(fid, fid, "", FindingStatus.Probable, FindingCategory.SafeTuning, Array.Empty<string>()))
            .ToList();
        return new AuditReport(id, DateTimeOffset.UnixEpoch, Build.Inventory(), findings, Array.Empty<Recommendation>());
    }

    [Fact]
    public void Comparer_detects_resolved_and_new()
    {
        var before = Report(Guid.NewGuid(), "A", "B", "C");
        var after = Report(Guid.NewGuid(), "B", "C", "D");
        var cmp = AuditComparer.Compare(before, after);

        Assert.Contains(cmp.Resolved, f => f.Id == "A");
        Assert.Contains(cmp.New, f => f.Id == "D");
        Assert.Equal(2, cmp.StillPresent.Count); // B, C
    }

    [Fact]
    public void MetricsHistory_rolls_at_capacity()
    {
        var h = new MetricsHistory(capacity: 3);
        for (int i = 0; i < 5; i++)
            h.Add(new Core.Abstractions.MetricSample(DateTimeOffset.UnixEpoch.AddSeconds(i), i * 10, 50, 0));
        Assert.Equal(3, h.Count);
        // Only the last 3 (cpu 20,30,40) remain.
        Assert.Equal(30, h.AverageCpu);
        Assert.Equal(40, h.PeakCpu);
    }
}
