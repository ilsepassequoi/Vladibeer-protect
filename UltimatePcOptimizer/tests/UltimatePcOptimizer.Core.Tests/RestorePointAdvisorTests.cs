using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RestorePointAdvisorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void No_restore_point_is_none()
    {
        var a = RestorePointAdvisor.Assess(null, Now, aboutToApplyChanges: false);
        Assert.Equal(RestorePointFreshness.None, a.Freshness);
    }

    [Fact]
    public void A_future_timestamp_is_treated_as_none_not_fresh()
    {
        var a = RestorePointAdvisor.Assess(Now.AddHours(3), Now, aboutToApplyChanges: false);
        Assert.Equal(RestorePointFreshness.None, a.Freshness);
        Assert.Contains("incohérent", a.Guidance);
    }

    [Theory]
    [InlineData(2, RestorePointFreshness.Fresh)]
    [InlineData(24, RestorePointFreshness.Fresh)]     // borne incluse
    [InlineData(25, RestorePointFreshness.Aging)]
    public void Freshness_by_hours(int hoursAgo, RestorePointFreshness expected)
        => Assert.Equal(expected, RestorePointAdvisor.Assess(Now.AddHours(-hoursAgo), Now, false).Freshness);

    [Theory]
    [InlineData(3, RestorePointFreshness.Aging)]
    [InlineData(7, RestorePointFreshness.Aging)]      // borne incluse
    [InlineData(8, RestorePointFreshness.Stale)]
    [InlineData(30, RestorePointFreshness.Stale)]
    public void Freshness_by_days(int daysAgo, RestorePointFreshness expected)
        => Assert.Equal(expected, RestorePointAdvisor.Assess(Now.AddDays(-daysAgo), Now, false).Freshness);

    [Fact]
    public void Not_applying_never_asks_to_create()
    {
        var a = RestorePointAdvisor.Assess(null, Now, aboutToApplyChanges: false);
        Assert.False(a.ShouldCreateBeforeChanges);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(10 * 24)]   // stale
    [InlineData(48)]        // aging
    public void Applying_without_a_fresh_point_asks_to_create(int? hoursAgo)
    {
        var last = hoursAgo is null ? (DateTimeOffset?)null : Now.AddHours(-hoursAgo.Value);
        var a = RestorePointAdvisor.Assess(last, Now, aboutToApplyChanges: true);
        Assert.True(a.ShouldCreateBeforeChanges);
        Assert.Contains("Créez un point de restauration", a.Guidance);
    }

    [Fact]
    public void Applying_with_a_fresh_point_does_not_ask_to_create()
    {
        var a = RestorePointAdvisor.Assess(Now.AddHours(-2), Now, aboutToApplyChanges: true);
        Assert.False(a.ShouldCreateBeforeChanges);
        Assert.Contains("Filet de sécurité en place", a.Guidance);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(2, true)]
    [InlineData(240, true)]
    public void Never_promises_fps(int? hoursAgo, bool applying)
    {
        var last = hoursAgo is null ? (DateTimeOffset?)null : Now.AddHours(-hoursAgo.Value);
        var a = RestorePointAdvisor.Assess(last, Now, applying);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }
}
