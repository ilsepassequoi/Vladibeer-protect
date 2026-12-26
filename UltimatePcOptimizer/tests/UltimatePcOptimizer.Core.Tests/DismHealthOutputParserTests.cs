using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DismHealthOutputParserTests
{
    private const string Header =
        "Deployment Image Servicing and Management tool\nVersion: 10.0.22621.1\n\nImage Version: 10.0.22621.1\n\n";

    [Fact]
    public void Healthy_phrase_maps_to_healthy()
    {
        var s = DismHealthOutputParser.Parse(Header + "No component store corruption detected.\nThe operation completed successfully.");
        Assert.Equal(ComponentHealthState.Healthy, s);
    }

    [Fact]
    public void Repairable_phrase_maps_to_repairable()
    {
        var s = DismHealthOutputParser.Parse(Header + "The component store is repairable.\nThe operation completed successfully.");
        Assert.Equal(ComponentHealthState.Repairable, s);
    }

    [Fact]
    public void Matching_is_case_insensitive()
    {
        var s = DismHealthOutputParser.Parse("THE COMPONENT STORE IS REPAIRABLE.");
        Assert.Equal(ComponentHealthState.Repairable, s);
    }

    [Fact]
    public void Noise_around_the_marker_is_tolerated()
    {
        var s = DismHealthOutputParser.Parse("[==========================100.0%==========================]\nNo component store corruption detected.\n");
        Assert.Equal(ComponentHealthState.Healthy, s);
    }

    [Fact]
    public void A_nonzero_exit_code_is_undetermined_even_with_healthy_text()
    {
        var s = DismHealthOutputParser.Parse("No component store corruption detected.", exitCode: 1);
        Assert.Equal(ComponentHealthState.Undetermined, s);
    }

    [Fact]
    public void Unrecognized_output_is_undetermined()
    {
        var s = DismHealthOutputParser.Parse("Une console en français qui ne contient pas le marqueur attendu.");
        Assert.Equal(ComponentHealthState.Undetermined, s);
    }

    [Fact]
    public void Empty_output_is_undetermined()
    {
        Assert.Equal(ComponentHealthState.Undetermined, DismHealthOutputParser.Parse(""));
        Assert.Equal(ComponentHealthState.Undetermined, DismHealthOutputParser.Parse("   \n  "));
    }

    [Fact]
    public void Advise_shortcut_composes_with_the_advisor()
    {
        var advice = DismHealthOutputParser.Advise("The component store is repairable.");
        Assert.Equal(IntegrityAction.RepairWithDism, advice.Action);
    }

    [Fact]
    public void Null_output_throws()
        => Assert.Throws<ArgumentNullException>(() => DismHealthOutputParser.Parse(null!));
}
