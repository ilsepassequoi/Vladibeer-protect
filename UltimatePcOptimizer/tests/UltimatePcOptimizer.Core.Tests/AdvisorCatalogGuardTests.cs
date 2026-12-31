using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

/// <summary>
/// Garde-fou de DISCIPLINE d'honnêteté (fiche 00). La règle de vérité exige que chaque conseiller guidé
/// (classe « *Advisor » de <c>UltimatePcOptimizer.Core.Diagnostics</c>) passe la vérification « ne promet
/// jamais de FPS » — soit via le balayage central <see cref="AdvisorHonestyInvariantTests"/>, soit via son
/// propre test <c>Never_promises_fps</c>. Ce garde-fou empêche qu'un NOUVEAU conseiller soit ajouté sans que
/// l'auteur décide consciemment de le soumettre à cette vérification : il échoue dès qu'un « *Advisor »
/// apparaît ou disparaît sans que cette liste soit mise à jour, avec un message qui rappelle quoi faire.
/// </summary>
public class AdvisorCatalogGuardTests
{
    // Conseillers guidés connus et revus pour l'honnêteté (FPS). En AJOUTER un ici impose aussi de le
    // couvrir par le balayage central ou par son propre test Never_promises_fps.
    private static readonly HashSet<string> KnownReviewedAdvisors = new(StringComparer.Ordinal)
    {
        "AccessibilityShortcutAdvisor",
        "AdaptiveSyncAdvisor",
        "AmbientOcclusionAdvisor",
        "AmdAntiLagAdvisor",
        "AngleSnappingAdvisor",
        "AntiAliasingAdvisor",
        "AntivirusExclusionAdvisor",
        "AudioBitDepthAdvisor",
        "AudioBufferSizeAdvisor",
        "AudioEnhancementsAdvisor",
        "AudioExclusiveModeAdvisor",
        "AudioSampleRateAdvisor",
        "AutoHdrAdvisor",
        "BFramesAdvisor",
        "BacklightStrobingAdvisor",
        "BloomLensFlareAdvisor",
        "BrowserSourceAdvisor",
        "CaptureCardPassthroughAdvisor",
        "CaseAirflowAdvisor",
        "CloudSyncAdvisor",
        "CommunicationsDuckingAdvisor",
        "ComponentStoreAdvisor",
        "ConnectionMediumAdvisor",
        "ControllerConnectionAdvisor",
        "ControllerDeadzoneAdvisor",
        "ChromaKeyAdvisor",
        "ChromaSubsamplingAdvisor",
        "ColorBitDepthAdvisor",
        "ColorRangeAdvisor",
        "CoreParkingAdvisor",
        "CpuAffinityAdvisor",
        "CpuCStatesAdvisor",
        "CpuCoreAdvisor",
        "CpuMitigationsAdvisor",
        "CrowdDensityAdvisor",
        "DefaultCommunicationDeviceAdvisor",
        "DeliveryOptimizationAdvisor",
        "DigitalVibranceAdvisor",
        "DiskSpaceAdvisor",
        "DisplayCableAdvisor",
        "DisplayLinkBandwidthAdvisor",
        "DisplayOutputPortAdvisor",
        "DirectStorageAdvisor",
        "DisplayScalingAdvisor",
        "DisplayScalingModeAdvisor",
        "DnsResolverAdvisor",
        "DownsamplingAdvisor",
        "DpcLatencyAdvisor",
        "DrawDistanceAdvisor",
        "DriverBranchAdvisor",
        "EncoderPresetAdvisor",
        "EncoderSelectionAdvisor",
        "FanCurveAdvisor",
        "FastStartupAdvisor",
        "FastSyncAdvisor",
        "FieldOfViewAdvisor",
        "FocusAssistAdvisor",
        "FoliageQualityAdvisor",
        "FrameCapMethodAdvisor",
        "FrameGenerationAdvisor",
        "FullscreenOptimizationsAdvisor",
        "GameDriveMediaAdvisor",
        "GpuPreferenceAdvisor",
        "GpuOverclockAdvisor",
        "GpuSchedulingAdvisor",
        "HairQualityAdvisor",
        "HardwareAccelerationAdvisor",
        "HdrAdvisor",
        "HeadsetAudioConnectionAdvisor",
        "ImageSharpeningAdvisor",
        "IngestServerAdvisor",
        "InstantReplayAdvisor",
        "IntegerScalingAdvisor",
        "IntegrityCheckAdvisor",
        "Ipv6Advisor",
        "JumboFramesAdvisor",
        "KeyboardActuationAdvisor",
        "KeyboardConnectionAdvisor",
        "KeyboardPollingAdvisor",
        "KeyboardRolloverAdvisor",
        "LaunchOptionsAdvisor",
        "LiveWallpaperAdvisor",
        "LocalDimmingAdvisor",
        "MaximumProcessorStateAdvisor",
        "MemoryCapacityAdvisor",
        "MemoryCompressionAdvisor",
        "MemoryIntegrityAdvisor",
        "MemoryProfileAdvisor",
        "MicActivationModeAdvisor",
        "MicCompressorAdvisor",
        "MicLimiterAdvisor",
        "MicMonitoringAdvisor",
        "MicMonoDownmixAdvisor",
        "MicNoiseGateAdvisor",
        "MicNoiseSuppressionAdvisor",
        "MinimumProcessorStateAdvisor",
        "MixedRefreshRateAdvisor",
        "MmcssResponsivenessAdvisor",
        "MonitorInputLagModeAdvisor",
        "MonitorOverdriveAdvisor",
        "MonitorRefreshOverclockAdvisor",
        "MouseConnectionAdvisor",
        "MouseDebounceAdvisor",
        "MouseDpiStepAdvisor",
        "MouseInputAdvisor",
        "MouseLiftOffDistanceAdvisor",
        "MouseSurfaceAdvisor",
        "MsiModeAdvisor",
        "MultiPlaneOverlayAdvisor",
        "MuxSwitchAdvisor",
        "NagleAdvisor",
        "NatTypeAdvisor",
        "NetworkAdapterTuningAdvisor",
        "NetworkLinkAdvisor",
        "NetworkThrottlingIndexAdvisor",
        "NightLightAdvisor",
        "OledBurnInCareAdvisor",
        "OverlayConflictAdvisor",
        "PagefileAdvisor",
        "PcieAspmAdvisor",
        "PcieLinkAdvisor",
        "ParticleQualityAdvisor",
        "PeripheralSoftwareOverheadAdvisor",
        "PhysicsQualityAdvisor",
        "PointerPrecisionAdvisor",
        "PointerSpeedAdvisor",
        "PowerModeSliderAdvisor",
        "PowerPlanAdvisor",
        "PowerSourceAdvisor",
        "PowerThrottlingAdvisor",
        "PrecisionBoostOverdriveAdvisor",
        "ProcessPriorityAdvisor",
        "PsuAdequacyAdvisor",
        "QosDscpAdvisor",
        "RawInputAdvisor",
        "RayTracingAdvisor",
        "ReceiveSideScalingAdvisor",
        "ReflectionsAdvisor",
        "RefreshRateAdvisor",
        "RefreshRateSelectionAdvisor",
        "ReplayBufferAdvisor",
        "ResizableBarAdvisor",
        "ResolutionScalingAdvisor",
        "RestorePointAdvisor",
        "SearchIndexingAdvisor",
        "SecondaryMonitorAdvisor",
        "SecureBootGamingAdvisor",
        "ServerRegionAdvisor",
        "ShaderCacheAdvisor",
        "ShadowBoostAdvisor",
        "ShadowQualityAdvisor",
        "SimultaneousMultithreadingAdvisor",
        "SnapTapSocdAdvisor",
        "SpatialAudioAdvisor",
        "SqmShaperAdvisor",
        "SrgbClampAdvisor",
        "SteamInputAdvisor",
        "StorageOptimizeAdvisor",
        "StreamAudioBitrateAdvisor",
        "StreamCaptureMethodAdvisor",
        "StreamDelayAdvisor",
        "StreamFrameRateAdvisor",
        "StreamHealthAdvisor",
        "StreamKeyframeAdvisor",
        "StreamLatencyModeAdvisor",
        "StreamOutputDownscaleAdvisor",
        "StreamPreviewRenderAdvisor",
        "StreamRateControlAdvisor",
        "StreamingBitrateAdvisor",
        "StorageSenseAdvisor",
        "SysMainAdvisor",
        "TcpAutotuningAdvisor",
        "TelemetryServiceAdvisor",
        "TessellationAdvisor",
        "TextureFilteringAdvisor",
        "TextureQualityAdvisor",
        "ThermalPasteAdvisor",
        "ThreadedOptimizationAdvisor",
        "TimerResolutionAdvisor",
        "UndervoltAdvisor",
        "UploadHeadroomAdvisor",
        "UpscalingAdvisor",
        "UsbControllerSharingAdvisor",
        "UsbSelectiveSuspendAdvisor",
        "VariableRateShadingAdvisor",
        "VramCapacityAdvisor",
        "WaterQualityAdvisor",
        "WebcamCaptureAdvisor",
        "WidgetsBoardAdvisor",
        "WindowsKeyLockAdvisor",
        "WindowsUpdateInterruptionAdvisor",
        "WindowsVisualEffectsAdvisor",
        "WriteCachingAdvisor",
        "VramHeadroomAdvisor",
        "VisualClarityEffectsAdvisor",
        "VolumetricEffectsAdvisor",
        "VSyncAdvisor",
        "VrrFlickerAdvisor",
        "WifiLinkAdvisor",
        "WindowedGameOptimizationsAdvisor",
        "Win32PrioritySeparationAdvisor"
    };

    private static IReadOnlyCollection<string> DiscoverAdvisorNames()
        => typeof(FpsClaimDetector).Assembly.GetTypes()
            .Where(t => t.IsClass
                        && t.IsAbstract && t.IsSealed            // classe statique
                        && t.Namespace == "UltimatePcOptimizer.Core.Diagnostics"
                        && t.Name.EndsWith("Advisor", StringComparison.Ordinal))
            .Select(t => t.Name)
            .ToArray();

    [Fact]
    public void Every_advisor_is_registered_as_honesty_reviewed()
    {
        var discovered = DiscoverAdvisorNames().ToHashSet(StringComparer.Ordinal);

        var newlyAdded = discovered.Except(KnownReviewedAdvisors).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        var removed = KnownReviewedAdvisors.Except(discovered).OrderBy(n => n, StringComparer.Ordinal).ToArray();

        Assert.True(
            newlyAdded.Length == 0,
            "Nouveau(x) conseiller(s) « *Advisor » non enregistré(s) : " + string.Join(", ", newlyAdded) +
            ". Ajoute-le(s) au balayage d'honnêteté (AdvisorHonestyInvariantTests) ou donne-lui un test " +
            "Never_promises_fps, PUIS ajoute son nom à KnownReviewedAdvisors.");

        Assert.True(
            removed.Length == 0,
            "Conseiller(s) listé(s) mais introuvable(s) (renommé/supprimé ?) : " + string.Join(", ", removed) +
            ". Mets KnownReviewedAdvisors à jour.");
    }

    [Fact]
    public void The_catalog_is_not_empty()
        => Assert.NotEmpty(DiscoverAdvisorNames());
}
