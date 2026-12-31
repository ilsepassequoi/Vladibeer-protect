using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CommunicationsDuckingAdvisorTests
{
    [Fact]
    public void Do_nothing_is_already_ideal()
    {
        var a = CommunicationsDuckingAdvisor.Advise(CommunicationsDuckingMode.DoNothing, UsageScenario.Streaming);
        Assert.Equal(CommunicationsDuckingVerdict.AlreadyDoNothing, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(CommunicationsDuckingMode.ReduceBy80)]
    [InlineData(CommunicationsDuckingMode.ReduceBy50)]
    [InlineData(CommunicationsDuckingMode.MuteOthers)]
    public void Any_ducking_mode_suggests_do_nothing(CommunicationsDuckingMode mode)
    {
        var a = CommunicationsDuckingAdvisor.Advise(mode, UsageScenario.General);
        Assert.Equal(CommunicationsDuckingVerdict.DuckingActiveConsiderDoNothing, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Ne rien faire", a.Advice);
    }

    [Fact]
    public void Streaming_scenario_adds_capture_note()
    {
        var stream = CommunicationsDuckingAdvisor.Advise(CommunicationsDuckingMode.ReduceBy80, UsageScenario.Streaming).Advice;
        var general = CommunicationsDuckingAdvisor.Advise(CommunicationsDuckingMode.ReduceBy80, UsageScenario.General).Advice;
        Assert.Contains("streaming", stream);
        Assert.DoesNotContain("streaming", general);
    }

    [Fact]
    public void Never_promises_fps_across_all_modes_and_scenarios()
    {
        foreach (var mode in new[] { CommunicationsDuckingMode.ReduceBy80, CommunicationsDuckingMode.ReduceBy50,
                     CommunicationsDuckingMode.MuteOthers, CommunicationsDuckingMode.DoNothing })
            foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                         UsageScenario.Streaming, UsageScenario.Mixed })
            {
                var advice = CommunicationsDuckingAdvisor.Advise(mode, scenario).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
