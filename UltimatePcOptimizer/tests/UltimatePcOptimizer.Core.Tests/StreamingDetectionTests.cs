using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamingDetectionTests
{
    private static SoftwareEntry Soft(string name) =>
        new(name, null, null, null, null, SoftwareCategory.Streaming);

    [Fact]
    public void Detects_obs_by_name()
    {
        var tools = StreamingMatcher.Match(new[] { Soft("OBS Studio") });
        Assert.Contains(tools, t => t.Id == "obs");
    }

    [Fact]
    public void Flags_config_present_when_id_in_set()
    {
        var tools = StreamingMatcher.Match(
            new[] { Soft("OBS Studio") },
            new HashSet<string> { "obs" });
        Assert.True(tools.Single(t => t.Id == "obs").ConfigPresent);
    }

    [Fact]
    public void No_false_positive()
        => Assert.Empty(StreamingMatcher.Match(new[] { Soft("Discord"), Soft("Spotify") }));

    [Fact]
    public void Rule_reports_detected_tools()
    {
        var inv = Build.Inventory() with
        {
            StreamingTools = new[] { new StreamingToolInfo("obs", "OBS Studio", true, "test") }
        };
        var r = new StreamingDetectionRule().Evaluate(new RuleContext(inv, UsageScenario.Streaming));
        Assert.True(r.Applicable);
        Assert.Equal(FindingStatus.Normal, r.Finding!.Status);
    }

    [Fact]
    public void Rule_skips_when_none()
        => Assert.False(new StreamingDetectionRule()
            .Evaluate(new RuleContext(Build.Inventory(), UsageScenario.Streaming)).Applicable);
}
