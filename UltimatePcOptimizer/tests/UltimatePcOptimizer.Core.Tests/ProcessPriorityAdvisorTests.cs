using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ProcessPriorityAdvisorTests
{
    [Fact]
    public void Normal_is_recommended_and_not_discouraged()
    {
        var a = ProcessPriorityAdvisor.Advise(ProcessPriorityChoice.Normal);
        Assert.Equal(ProcessPriorityVerdict.Recommended, a.Verdict);
        Assert.False(a.ChangeDiscouraged);
    }

    [Fact]
    public void AboveNormal_is_optional()
    {
        var a = ProcessPriorityAdvisor.Advise(ProcessPriorityChoice.AboveNormal);
        Assert.Equal(ProcessPriorityVerdict.Optional, a.Verdict);
        Assert.False(a.ChangeDiscouraged);
    }

    [Fact]
    public void High_is_discouraged()
    {
        var a = ProcessPriorityAdvisor.Advise(ProcessPriorityChoice.High);
        Assert.Equal(ProcessPriorityVerdict.Discouraged, a.Verdict);
        Assert.True(a.ChangeDiscouraged);
    }

    [Fact]
    public void Realtime_is_strongly_discouraged()
    {
        var a = ProcessPriorityAdvisor.Advise(ProcessPriorityChoice.Realtime);
        Assert.Equal(ProcessPriorityVerdict.StronglyDiscouraged, a.Verdict);
        Assert.True(a.ChangeDiscouraged);
    }

    [Theory]
    [InlineData(ProcessPriorityChoice.Normal)]
    [InlineData(ProcessPriorityChoice.AboveNormal)]
    [InlineData(ProcessPriorityChoice.High)]
    [InlineData(ProcessPriorityChoice.Realtime)]
    public void Never_promises_fps(ProcessPriorityChoice choice)
    {
        var a = ProcessPriorityAdvisor.Advise(choice);
        Assert.DoesNotMatch(@"\+?\s*\d+\s*%?\s*fps", a.Advice.ToLowerInvariant());
        Assert.Equal(choice, a.Choice);
    }

    [Fact]
    public void Realtime_advice_warns_about_starving_the_system()
    {
        var a = ProcessPriorityAdvisor.Advise(ProcessPriorityChoice.Realtime);
        Assert.Contains("priver", a.Advice);
    }
}
