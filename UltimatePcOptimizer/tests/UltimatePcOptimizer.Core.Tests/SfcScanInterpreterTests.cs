using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SfcScanInterpreterTests
{
    [Fact]
    public void No_violations_is_clean()
    {
        var a = SfcScanInterpreter.Interpret(
            "Windows Resource Protection did not find any integrity violations.");
        Assert.Equal(SfcScanOutcome.NoViolations, a.Outcome);
        Assert.Equal(SfcSeverity.None, a.Severity);
    }

    [Fact]
    public void Repaired_successfully_is_info()
    {
        var a = SfcScanInterpreter.Interpret(
            "Windows Resource Protection found corrupt files and successfully repaired them.");
        Assert.Equal(SfcScanOutcome.RepairedSuccessfully, a.Outcome);
        Assert.Equal(SfcSeverity.Info, a.Severity);
    }

    [Fact]
    public void Some_unrepaired_is_serious_and_points_to_dism()
    {
        var a = SfcScanInterpreter.Interpret(
            "Windows Resource Protection found corrupt files but was unable to fix some of them.");
        Assert.Equal(SfcScanOutcome.SomeUnrepaired, a.Outcome);
        Assert.Equal(SfcSeverity.Serious, a.Severity);
        Assert.Contains("RestoreHealth", a.Guidance, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Could_not_perform_is_a_warning()
    {
        var a = SfcScanInterpreter.Interpret(
            "Windows Resource Protection could not perform the requested operation.");
        Assert.Equal(SfcScanOutcome.CouldNotPerform, a.Outcome);
        Assert.Equal(SfcSeverity.Warning, a.Severity);
    }

    [Fact]
    public void Unrecognized_output_is_flagged()
    {
        var a = SfcScanInterpreter.Interpret("Protection des ressources Windows n'a trouvé aucune violation.");
        Assert.Equal(SfcScanOutcome.Unrecognized, a.Outcome);
    }

    [Fact]
    public void Matching_is_case_insensitive_and_tolerates_noise()
    {
        var a = SfcScanInterpreter.Interpret(
            "Beginning verification phase of system scan.\nVerification 100% complete.\n" +
            "WINDOWS RESOURCE PROTECTION DID NOT FIND ANY INTEGRITY VIOLATIONS.\n");
        Assert.Equal(SfcScanOutcome.NoViolations, a.Outcome);
    }

    [Fact]
    public void Unrepaired_takes_priority_if_both_phrases_somehow_appear()
    {
        var a = SfcScanInterpreter.Interpret(
            "successfully repaired some; but was unable to fix some of them.");
        Assert.Equal(SfcScanOutcome.SomeUnrepaired, a.Outcome);
    }

    [Theory]
    [InlineData("Windows Resource Protection did not find any integrity violations.")]
    [InlineData("found corrupt files and successfully repaired them.")]
    [InlineData("found corrupt files but was unable to fix some of them.")]
    [InlineData("could not perform the requested operation.")]
    [InlineData("gibberish")]
    public void Never_promises_fps(string output)
    {
        var a = SfcScanInterpreter.Interpret(output);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }

    [Fact]
    public void Repair_outcomes_state_they_are_not_run_automatically()
    {
        foreach (var output in new[]
        {
            "found corrupt files but was unable to fix some of them.",
            "could not perform the requested operation.",
        })
        {
            var a = SfcScanInterpreter.Interpret(output);
            Assert.Contains("automatiquement", a.Guidance, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Null_output_throws()
        => Assert.Throws<ArgumentNullException>(() => SfcScanInterpreter.Interpret(null!));
}
