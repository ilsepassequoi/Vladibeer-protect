using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PagefileAdvisorTests
{
    [Fact]
    public void Disabled_is_action_recommended_with_change()
    {
        var a = PagefileAdvisor.Advise(32, PagefileConfiguration.Disabled);
        Assert.Equal(PagefileVerdict.ActionRecommended, a.Verdict);
        Assert.True(a.ChangeRecommended);
    }

    [Fact]
    public void System_managed_is_optimal_and_needs_no_change()
    {
        var a = PagefileAdvisor.Advise(16, PagefileConfiguration.SystemManaged);
        Assert.Equal(PagefileVerdict.Optimal, a.Verdict);
        Assert.False(a.ChangeRecommended);
    }

    [Fact]
    public void Custom_fixed_is_acceptable_and_needs_no_change()
    {
        var a = PagefileAdvisor.Advise(16, PagefileConfiguration.CustomFixed);
        Assert.Equal(PagefileVerdict.Acceptable, a.Verdict);
        Assert.False(a.ChangeRecommended);
    }

    [Fact]
    public void Disabled_on_low_ram_calls_out_the_elevated_risk()
    {
        var a = PagefileAdvisor.Advise(8, PagefileConfiguration.Disabled);
        Assert.Contains("risque est élevé", a.Note);
    }

    [Fact]
    public void Disabled_on_high_ram_still_warns_but_without_low_ram_wording()
    {
        var a = PagefileAdvisor.Advise(64, PagefileConfiguration.Disabled);
        Assert.Equal(PagefileVerdict.ActionRecommended, a.Verdict);
        Assert.DoesNotContain("risque est élevé", a.Note);
    }

    [Fact]
    public void Never_promises_fps_and_debunks_the_myth()
    {
        var a = PagefileAdvisor.Advise(16, PagefileConfiguration.Disabled);
        Assert.Contains("mythe", a.Note);
        Assert.Contains("n'augmente pas les FPS", a.Note);
    }

    [Fact]
    public void Low_ram_threshold_is_exclusive_at_the_boundary()
    {
        // Exactly at the threshold is NOT "low RAM".
        var atBoundary = PagefileAdvisor.Advise(PagefileAdvisor.LowRamGib, PagefileConfiguration.Disabled);
        Assert.DoesNotContain("risque est élevé", atBoundary.Note);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-4)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Rejects_non_positive_or_non_finite_ram(double ram)
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => PagefileAdvisor.Advise(ram, PagefileConfiguration.SystemManaged));

    [Fact]
    public void Echoes_inputs_in_the_result()
    {
        var a = PagefileAdvisor.Advise(24, PagefileConfiguration.CustomFixed);
        Assert.Equal(24, a.TotalRamGib);
        Assert.Equal(PagefileConfiguration.CustomFixed, a.Configuration);
    }
}
