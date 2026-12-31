using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FrametimeConsistencyGraderTests
{
    [Theory]
    [InlineData(100, 90, FrameConsistency.Smooth)]
    [InlineData(100, 80, FrameConsistency.Smooth)]      // borne haute incluse
    [InlineData(100, 70, FrameConsistency.Acceptable)]
    [InlineData(100, 65, FrameConsistency.Acceptable)]  // borne incluse
    [InlineData(100, 55, FrameConsistency.Inconsistent)]
    [InlineData(100, 50, FrameConsistency.Inconsistent)] // borne incluse
    [InlineData(100, 40, FrameConsistency.VeryInconsistent)]
    [InlineData(100, 100, FrameConsistency.Smooth)]     // 1%low = moyenne (parfait)
    public void Grades_by_ratio(double avg, double low, FrameConsistency expected)
        => Assert.Equal(expected, FrametimeConsistencyGrader.Grade(avg, low).Consistency);

    [Theory]
    [InlineData(0, 50)]
    [InlineData(-10, 50)]
    [InlineData(100, 0)]
    [InlineData(100, -5)]
    [InlineData(100, 120)]   // 1%low > moyenne : physiquement impossible
    public void Invalid_inputs_are_unknown(double avg, double low)
    {
        var a = FrametimeConsistencyGrader.Grade(avg, low);
        Assert.Equal(FrameConsistency.Unknown, a.Consistency);
        Assert.Equal(0, a.LowToAverageRatio);
    }

    [Fact]
    public void Reports_the_measured_values_and_ratio()
    {
        var a = FrametimeConsistencyGrader.Grade(200, 120);
        Assert.Equal(200, a.AverageFps);
        Assert.Equal(120, a.OnePercentLowFps);
        Assert.Equal(0.6, a.LowToAverageRatio);
        Assert.Equal(FrameConsistency.Inconsistent, a.Consistency);
    }

    [Fact]
    public void Inconsistent_note_steers_toward_regularity_not_the_average()
    {
        var a = FrametimeConsistencyGrader.Grade(240, 120); // ratio 0,5
        Assert.Equal(FrameConsistency.Inconsistent, a.Consistency);
        Assert.Contains("RÉGULARITÉ", a.Note);
        Assert.False(string.IsNullOrWhiteSpace(a.Note));
    }

    [Fact]
    public void A_high_average_with_a_low_one_percent_low_is_not_called_smooth()
    {
        // 300 de moyenne mais 1%low à 120 : l'expérience saccade malgré une "belle" moyenne.
        var a = FrametimeConsistencyGrader.Grade(300, 120);
        Assert.Equal(FrameConsistency.VeryInconsistent, a.Consistency);
    }
}
