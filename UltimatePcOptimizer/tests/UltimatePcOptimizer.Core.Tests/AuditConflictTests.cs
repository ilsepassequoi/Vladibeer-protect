using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

/// <summary>
/// Covers the AuditService path that turns a rule conflict into a "to verify" finding
/// (spec fiche 12). The shipped catalog has no conflicting rules, so this uses two
/// fakes that write different values to the same backup key.
/// </summary>
public class AuditConflictTests
{
    private sealed class FakeRule : IOptimizationRule
    {
        private readonly string _value;
        public FakeRule(string id, string value) { Id = id; _value = value; }
        public string Id { get; }
        public int Version => 1;
        public string Title => Id;

        public RuleResult Evaluate(RuleContext context) => new()
        {
            Applicable = true,
            Recommendation = new Recommendation
            {
                RuleId = Id, Title = Id, Explanation = "", ExpectedEffect = "", RollbackPlan = "revert",
                Change = new PlannedChange
                {
                    Kind = ChangeKind.RegistryValue, Target = "HKCU\\X\\V",
                    DesiredValue = _value, BackupKey = "HKCU\\X\\V"
                }
            }
        };
    }

    [Fact]
    public async Task Conflicting_rules_produce_a_to_verify_finding()
    {
        var engine = new RuleEngine(new IOptimizationRule[]
        {
            new FakeRule("RULE.A", "1"),
            new FakeRule("RULE.B", "0"),
        });
        var audit = new AuditService(new FakeInventoryProvider(Build.Inventory()), engine);

        var report = await audit.RunAsync(UsageScenario.General);

        var conflict = Assert.Single(report.Findings, f => f.Id.StartsWith("CONFLICT."));
        Assert.Equal(FindingStatus.ToVerify, conflict.Status);
        // Both recommendations are still present (the conflict is surfaced, not hidden).
        Assert.Contains(report.Recommendations, r => r.RuleId == "RULE.A");
        Assert.Contains(report.Recommendations, r => r.RuleId == "RULE.B");
    }

    [Fact]
    public async Task No_conflict_finding_when_values_agree()
    {
        var engine = new RuleEngine(new IOptimizationRule[]
        {
            new FakeRule("RULE.A", "1"),
            new FakeRule("RULE.B", "1"),
        });
        var audit = new AuditService(new FakeInventoryProvider(Build.Inventory()), engine);
        var report = await audit.RunAsync(UsageScenario.General);
        Assert.DoesNotContain(report.Findings, f => f.Id.StartsWith("CONFLICT."));
    }
}
