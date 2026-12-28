using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GraphicsSettingsReportTests
{
    private static RayTracingAdvice Rt(bool gpuBound, bool enabled = true, bool supported = true) =>
        RayTracingAdvisor.Advise(supported, enabled, gpuBound, UsageScenario.General);

    private static ShadowQualityAdvice Sh(ShadowQualityLevel level, bool gpuBound) =>
        ShadowQualityAdvisor.Advise(level, gpuBound);

    private static AntiAliasingAdvice Aa(AntiAliasingMethod m, bool gpuBound) =>
        AntiAliasingAdvisor.Advise(m, gpuBound);

    private static AmbientOcclusionAdvice Ao(AmbientOcclusionMethod m, bool gpuBound) =>
        AmbientOcclusionAdvisor.Advise(m, gpuBound);

    [Fact]
    public void Null_subadvices_throw()
    {
        var rt = Rt(false); var sh = Sh(ShadowQualityLevel.High, false);
        var aa = Aa(AntiAliasingMethod.Smaa, false); var ao = Ao(AmbientOcclusionMethod.Hbao, false);
        Assert.Throws<ArgumentNullException>(() => GraphicsSettingsReport.Evaluate(null!, sh, aa, ao));
        Assert.Throws<ArgumentNullException>(() => GraphicsSettingsReport.Evaluate(rt, null!, aa, ao));
        Assert.Throws<ArgumentNullException>(() => GraphicsSettingsReport.Evaluate(rt, sh, null!, ao));
        Assert.Throws<ArgumentNullException>(() => GraphicsSettingsReport.Evaluate(rt, sh, aa, null!));
    }

    [Fact]
    public void All_balanced_is_balanced()
    {
        var r = GraphicsSettingsReport.Evaluate(
            Rt(false, enabled: true), Sh(ShadowQualityLevel.High, false),
            Aa(AntiAliasingMethod.Smaa, false), Ao(AmbientOcclusionMethod.Hbao, false));
        Assert.Equal(GraphicsSettingsReadiness.Balanced, r.Readiness);
        Assert.Contains("equilibres", r.Summary);
    }

    [Fact]
    public void Ray_tracing_dominates_when_it_acts()
    {
        var rt = Rt(true, enabled: true);          // GpuBoundDisableOrLower -> acts
        var sh = Sh(ShadowQualityLevel.Ultra, true); // also acts
        var r = GraphicsSettingsReport.Evaluate(rt, sh,
            Aa(AntiAliasingMethod.Msaa, true), Ao(AmbientOcclusionMethod.Rtao, true));
        Assert.Equal(GraphicsSettingsReadiness.ActionWouldFreeBudget, r.Readiness);
        Assert.Equal(rt.Advice, r.PrimaryStep);
        Assert.Contains("lancer de rayons", r.Summary);
    }

    [Fact]
    public void Shadows_dominate_when_rt_does_not_act()
    {
        var rt = Rt(true, enabled: false);           // GpuBoundKeepOff -> does not act
        var sh = Sh(ShadowQualityLevel.Ultra, true); // acts
        var r = GraphicsSettingsReport.Evaluate(rt, sh,
            Aa(AntiAliasingMethod.Msaa, true), Ao(AmbientOcclusionMethod.Rtao, true));
        Assert.Equal(sh.Advice, r.PrimaryStep);
        Assert.Contains("ombres", r.Summary);
    }

    [Fact]
    public void Ambient_occlusion_dominates_last()
    {
        var rt = Rt(false, enabled: false, supported: false); // n/a, no act
        var sh = Sh(ShadowQualityLevel.Medium, false);        // balanced, no act
        var aa = Aa(AntiAliasingMethod.Smaa, false);          // ok, no act
        var ao = Ao(AmbientOcclusionMethod.Rtao, true);       // LowerFromRtaoExpensive -> acts
        var r = GraphicsSettingsReport.Evaluate(rt, sh, aa, ao);
        Assert.Equal(ao.Advice, r.PrimaryStep);
        Assert.Contains("occlusion ambiante", r.Summary);
    }

    [Fact]
    public void Never_promises_fps_across_representative_combinations()
    {
        foreach (var gpuBound in new[] { true, false })
            foreach (AntiAliasingMethod aaM in System.Enum.GetValues(typeof(AntiAliasingMethod)))
                foreach (AmbientOcclusionMethod aoM in System.Enum.GetValues(typeof(AmbientOcclusionMethod)))
                    foreach (ShadowQualityLevel shL in System.Enum.GetValues(typeof(ShadowQualityLevel)))
                    {
                        var r = GraphicsSettingsReport.Evaluate(
                            Rt(gpuBound, enabled: true), Sh(shL, gpuBound), Aa(aaM, gpuBound), Ao(aoM, gpuBound));
                        Assert.False(string.IsNullOrWhiteSpace(r.PrimaryStep));
                        Assert.False(string.IsNullOrWhiteSpace(r.Summary));
                        Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"FPS (étape) : « {r.PrimaryStep} »");
                        Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"FPS (résumé) : « {r.Summary} »");
                    }
    }
}
