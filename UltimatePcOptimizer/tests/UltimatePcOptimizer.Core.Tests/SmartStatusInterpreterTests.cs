using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SmartStatusInterpreterTests
{
    [Theory]
    [InlineData("OK")]
    [InlineData("ok")]
    [InlineData("Healthy")]
    [InlineData("Good")]
    [InlineData("false")]
    public void Healthy_statuses_are_healthy(string status)
        => Assert.Equal(DriveHealth.Healthy, SmartStatusInterpreter.Interpret(status).Health);

    [Theory]
    [InlineData("Pred Fail")]
    [InlineData("PredFail")]
    [InlineData("Failure predicted")]
    [InlineData("Error")]
    [InlineData("Bad")]
    [InlineData("true")]
    public void Failing_statuses_are_failing(string status)
        => Assert.Equal(DriveHealth.Failing, SmartStatusInterpreter.Interpret(status).Health);

    [Theory]
    [InlineData("Degraded")]
    [InlineData("Caution")]
    [InlineData("Warning")]
    [InlineData("Stressed")]
    public void Warning_statuses_are_warnings(string status)
        => Assert.Equal(DriveHealth.Warning, SmartStatusInterpreter.Interpret(status).Health);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Unknown")]
    [InlineData("gibberish-provider-string")]
    public void Unreadable_statuses_are_unknown(string? status)
        => Assert.Equal(DriveHealth.Unknown, SmartStatusInterpreter.Interpret(status).Health);

    [Fact]
    public void Failing_guidance_tells_the_user_to_back_up_now()
    {
        var a = SmartStatusInterpreter.Interpret("Pred Fail");
        Assert.Contains("IMMÉDIATEMENT", a.Guidance);
    }

    [Fact]
    public void App_never_touches_the_drive_on_a_problem()
    {
        foreach (var status in new[] { "Pred Fail", "Degraded" })
            Assert.Contains("ne touche pas au disque", SmartStatusInterpreter.Interpret(status).Guidance);
    }

    [Theory]
    [InlineData("OK")]
    [InlineData("Pred Fail")]
    [InlineData("Degraded")]
    [InlineData("")]
    public void Never_promises_fps(string status)
    {
        var a = SmartStatusInterpreter.Interpret(status);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }
}
