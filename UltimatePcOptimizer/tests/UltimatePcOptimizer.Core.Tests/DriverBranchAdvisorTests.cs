using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DriverBranchAdvisorTests
{
    private static readonly UsageScenario[] Scenarios =
    {
        UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed
    };

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Non_nvidia_is_not_applicable(UsageScenario scenario)
    {
        var a = DriverBranchAdvisor.Advise(false, DriverBranch.GameReady, scenario);
        Assert.Equal(DriverBranchVerdict.NotApplicableNonNvidia, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("AMD ou Intel", a.Advice);
    }

    [Fact]
    public void Unknown_branch_gives_no_advice()
    {
        var a = DriverBranchAdvisor.Advise(true, DriverBranch.Unknown, UsageScenario.Competitive);
        Assert.Equal(DriverBranchVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Game_ready_is_always_appropriate(UsageScenario scenario)
    {
        var a = DriverBranchAdvisor.Advise(true, DriverBranch.GameReady, scenario);
        Assert.Equal(DriverBranchVerdict.GameReadyAppropriate, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("défaut sûr", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    public void Studio_in_gaming_suggests_game_ready(UsageScenario scenario)
    {
        var a = DriverBranchAdvisor.Advise(true, DriverBranch.Studio, scenario);
        Assert.Equal(DriverBranchVerdict.StudioSuggestGameReadyForGaming, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("n'est pas chiffré", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Studio_in_creator_scenarios_is_an_ok_preference(UsageScenario scenario)
    {
        var a = DriverBranchAdvisor.Advise(true, DriverBranch.Studio, scenario);
        Assert.Equal(DriverBranchVerdict.StudioPreferenceOk, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("préférence valable", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var nvidia in new[] { true, false })
            foreach (var branch in new[] { DriverBranch.Unknown, DriverBranch.GameReady, DriverBranch.Studio })
                foreach (var s in Scenarios)
                {
                    var advice = DriverBranchAdvisor.Advise(nvidia, branch, s).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
