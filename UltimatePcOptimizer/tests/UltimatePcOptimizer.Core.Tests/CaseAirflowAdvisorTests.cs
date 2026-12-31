using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CaseAirflowAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void No_throttling_keeps_clean(bool dust, bool obstructed)
    {
        var a = CaseAirflowAdvisor.Advise(thermalThrottlingObserved: false,
            dustBuildupPresent: dust, airflowObstructed: obstructed);
        Assert.Equal(CaseAirflowVerdict.NoThrottlingKeepClean, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Dust_takes_priority(bool obstructed)
    {
        var a = CaseAirflowAdvisor.Advise(thermalThrottlingObserved: true,
            dustBuildupPresent: true, airflowObstructed: obstructed);
        Assert.Equal(CaseAirflowVerdict.CleanDustFirst, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("nettoyez", a.Advice);
    }

    [Fact]
    public void No_dust_but_obstructed_improves_airflow()
    {
        var a = CaseAirflowAdvisor.Advise(thermalThrottlingObserved: true,
            dustBuildupPresent: false, airflowObstructed: true);
        Assert.Equal(CaseAirflowVerdict.ImproveAirflow, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("aérations", a.Advice);
    }

    [Fact]
    public void Clean_and_clear_case_points_deeper()
    {
        var a = CaseAirflowAdvisor.Advise(thermalThrottlingObserved: true,
            dustBuildupPresent: false, airflowObstructed: false);
        Assert.Equal(CaseAirflowVerdict.CaseLevelClearLookDeeper, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("écartées", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var throttling in new[] { true, false })
            foreach (var dust in new[] { true, false })
                foreach (var obstructed in new[] { true, false })
                {
                    var advice = CaseAirflowAdvisor.Advise(throttling, dust, obstructed).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
