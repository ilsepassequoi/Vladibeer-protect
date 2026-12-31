using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamPreviewRenderAdvisorTests
{
    [Fact]
    public void Tight_gpu_and_can_forgo_disables_preview()
    {
        var a = StreamPreviewRenderAdvisor.Advise(gpuRenderTight: true, studioModeOn: false, canForgoPreview: true);
        Assert.Equal(StreamPreviewRenderVerdict.DisablePreviewToFreeGpu, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Disable_preview_takes_priority_over_studio_mode()
    {
        var a = StreamPreviewRenderAdvisor.Advise(gpuRenderTight: true, studioModeOn: true, canForgoPreview: true);
        Assert.Equal(StreamPreviewRenderVerdict.DisablePreviewToFreeGpu, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Tight_gpu_preview_needed_cuts_studio_mode_first()
    {
        var a = StreamPreviewRenderAdvisor.Advise(gpuRenderTight: true, studioModeOn: true, canForgoPreview: false);
        Assert.Equal(StreamPreviewRenderVerdict.DisableStudioModeKeepPreview, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Tight_gpu_single_preview_already_minimal_points_elsewhere()
    {
        var a = StreamPreviewRenderAdvisor.Advise(gpuRenderTight: true, studioModeOn: false, canForgoPreview: false);
        Assert.Equal(StreamPreviewRenderVerdict.PreviewNeededLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Headroom_with_studio_mode_is_fine()
    {
        var a = StreamPreviewRenderAdvisor.Advise(gpuRenderTight: false, studioModeOn: true, canForgoPreview: false);
        Assert.Equal(StreamPreviewRenderVerdict.StudioModeFineWithHeadroom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Headroom_simple_preview_needs_no_change()
    {
        var a = StreamPreviewRenderAdvisor.Advise(gpuRenderTight: false, studioModeOn: false, canForgoPreview: true);
        Assert.Equal(StreamPreviewRenderVerdict.PreviewFineNoChange, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_matches_expected_and_never_promises_fps()
    {
        foreach (var tight in new[] { true, false })
            foreach (var studio in new[] { true, false })
                foreach (var forgo in new[] { true, false })
                {
                    var a = StreamPreviewRenderAdvisor.Advise(tight, studio, forgo);
                    bool expectChange = tight && (forgo || studio);
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
