using System;
using System.Collections.Generic;
using System.Text.Json;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Reporting;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class JsonReportTests
{
    private static AuditReport SampleReport()
    {
        var finding = new AuditFinding("F1", "Titre constat", "Explication accentuée éàù",
            FindingStatus.Confirmed, FindingCategory.Stability, new[] { "WMI:Win32_DiskDrive" });

        var guided = new Recommendation
        {
            RuleId = "R_GUIDED", Title = "Conseil guidé", Explanation = "exp", ExpectedEffect = "effet",
            RollbackPlan = "revenir en arrière"
        };

        var auto = new Recommendation
        {
            RuleId = "R_AUTO", Title = "Changement auto", Explanation = "exp", ExpectedEffect = "effet",
            RollbackPlan = "restaurer la valeur",
            Change = new PlannedChange
            {
                Kind = ChangeKind.RegistryValue,
                Target = @"HKCU\Software\Test\Value",
                DesiredValue = "1",
                BackupKey = "bk-1"
            }
        };

        return new AuditReport(Guid.NewGuid(), DateTimeOffset.UtcNow,
            Build.Inventory(), new[] { finding }, new[] { guided, auto })
        {
            ScenarioLabel = "Competitive",
            RuleVersions = new Dictionary<string, int> { ["R_AUTO"] = 2, ["R_GUIDED"] = 1 }
        };
    }

    [Fact]
    public void Produces_valid_json_with_schema_and_identity()
    {
        var report = SampleReport();
        using var doc = JsonDocument.Parse(JsonReportWriter.Render(report));
        var root = doc.RootElement;

        Assert.Equal(JsonReportWriter.Schema, root.GetProperty("schema").GetString());
        Assert.Equal(report.AuditId.ToString(), root.GetProperty("auditId").GetString());
        Assert.Equal("Competitive", root.GetProperty("scenario").GetString());
    }

    [Fact]
    public void Serializes_enums_as_strings()
    {
        using var doc = JsonDocument.Parse(JsonReportWriter.Render(SampleReport()));
        var finding = doc.RootElement.GetProperty("findings")[0];
        Assert.Equal("Confirmed", finding.GetProperty("status").GetString());
        Assert.Equal("Stability", finding.GetProperty("category").GetString());
    }

    [Fact]
    public void Distinguishes_guided_from_automatic_change()
    {
        using var doc = JsonDocument.Parse(JsonReportWriter.Render(SampleReport()));
        var recs = doc.RootElement.GetProperty("recommendations");

        // Ordered: the automatic+reversible change comes before the guided one.
        var first = recs[0];
        Assert.Equal("R_AUTO", first.GetProperty("ruleId").GetString());
        Assert.False(first.GetProperty("guided").GetBoolean());
        var change = first.GetProperty("change");
        Assert.Equal("RegistryValue", change.GetProperty("kind").GetString());
        Assert.Equal(@"HKCU\Software\Test\Value", change.GetProperty("target").GetString());

        var second = recs[1];
        Assert.Equal("R_GUIDED", second.GetProperty("ruleId").GetString());
        Assert.True(second.GetProperty("guided").GetBoolean());
        Assert.Equal(JsonValueKind.Null, second.GetProperty("change").ValueKind);
    }

    [Fact]
    public void Keeps_accented_text_readable()
    {
        var json = JsonReportWriter.Render(SampleReport());
        Assert.Contains("accentuée", json); // not \u-escaped
    }

    [Fact]
    public void Rule_versions_are_present()
    {
        using var doc = JsonDocument.Parse(JsonReportWriter.Render(SampleReport()));
        var versions = doc.RootElement.GetProperty("ruleVersions");
        Assert.Equal(2, versions.GetProperty("R_AUTO").GetInt32());
        Assert.Equal(1, versions.GetProperty("R_GUIDED").GetInt32());
    }

    [Fact]
    public void Is_deterministic()
    {
        var report = SampleReport();
        Assert.Equal(JsonReportWriter.Render(report), JsonReportWriter.Render(report));
    }

    [Fact]
    public void Empty_report_still_valid_json()
    {
        var report = new AuditReport(Guid.NewGuid(), DateTimeOffset.UtcNow,
            Build.Inventory(), Array.Empty<AuditFinding>(), Array.Empty<Recommendation>());
        using var doc = JsonDocument.Parse(JsonReportWriter.Render(report));
        Assert.Equal(0, doc.RootElement.GetProperty("findings").GetArrayLength());
        Assert.Equal(0, doc.RootElement.GetProperty("recommendations").GetArrayLength());
    }

    [Fact]
    public void Null_report_throws()
        => Assert.Throws<ArgumentNullException>(() => JsonReportWriter.Render(null!));
}
