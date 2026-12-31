using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

/// <summary>
/// Garde-fou transversal de la règle de vérité (fiche 00) : AUCUN conseiller guidé ne doit produire
/// une promesse chiffrée de FPS, quel que soit l'état d'entrée. On balaie tous les conseillers avec
/// des entrées représentatives et on vérifie chaque texte via le détecteur partagé
/// <see cref="FpsClaimDetector"/>. Une régression de formulation dans n'importe quel conseiller
/// ferait échouer ce test en un seul endroit.
/// </summary>
public class AdvisorHonestyInvariantTests
{
    private static readonly UsageScenario[] Scenarios =
    {
        UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed
    };

    private static IEnumerable<string> AllGuidedAdvice()
    {
        // Pagefile (texte = Note)
        foreach (var cfg in new[] { PagefileConfiguration.SystemManaged, PagefileConfiguration.CustomFixed, PagefileConfiguration.Disabled })
            foreach (var ram in new[] { 8.0, 16.0, 32.0 })
                yield return PagefileAdvisor.Advise(ram, cfg).Note;

        // Nagle
        foreach (var s in Scenarios)
        {
            yield return NagleAdvisor.Advise(true, s).Advice;
            yield return NagleAdvisor.Advise(false, s).Advice;
        }

        // Adaptive sync
        foreach (var s in Scenarios)
            foreach (var supported in new[] { true, false })
                foreach (var enabled in new[] { true, false })
                    yield return AdaptiveSyncAdvisor.Advise(supported, enabled, s).Advice;

        // Mouse polling
        foreach (var hz in new[] { 125, 250, 500, 1000, 2000, 8000 })
            yield return MouseInputAdvisor.Advise(hz).Advice;

        // Connection medium
        foreach (var s in Scenarios)
            foreach (var m in new[] { ConnectionMedium.Ethernet, ConnectionMedium.WiFi, ConnectionMedium.Unknown })
                yield return ConnectionMediumAdvisor.Advise(m, s).Advice;

        // Disk space
        foreach (var (free, total) in new[] { (500.0, 1000.0), (120.0, 1000.0), (24.0, 100.0), (8.0, 100.0), (30.0, 1000.0) })
            yield return DiskSpaceAdvisor.Advise(free, total).Advice;

        // Process priority
        foreach (var c in new[] { ProcessPriorityChoice.Normal, ProcessPriorityChoice.AboveNormal, ProcessPriorityChoice.High, ProcessPriorityChoice.Realtime })
            yield return ProcessPriorityAdvisor.Advise(c).Advice;

        // Stream keyframe
        foreach (var sec in new[] { 0, 1, 2, 3, 4, 8 })
            yield return StreamKeyframeAdvisor.Advise(sec).Advice;

        // VRAM headroom
        foreach (var (used, total) in new[] { (2.0, 8.0), (7.0, 8.0), (7.9, 8.0), (8.0, 8.0) })
            yield return VramHeadroomAdvisor.Advise(used, total).Advice;

        // Pointer precision
        foreach (var s in Scenarios)
        {
            yield return PointerPrecisionAdvisor.Advise(true, s).Advice;
            yield return PointerPrecisionAdvisor.Advise(false, s).Advice;
        }

        // Network link
        foreach (var mbps in new[] { 10, 100, 1000, 2500 })
            foreach (var duplex in new[] { true, false })
                yield return NetworkLinkAdvisor.Advise(mbps, duplex).Advice;

        // Power source
        foreach (var laptop in new[] { true, false })
            foreach (var battery in new[] { true, false })
                yield return PowerSourceAdvisor.Advise(laptop, battery).Advice;

        // Wi-Fi link
        foreach (var s in Scenarios)
            foreach (var band in new[] { WifiBand.TwoPointFourGhz, WifiBand.FiveGhz, WifiBand.SixGhz, WifiBand.Unknown })
                foreach (var rssi in new[] { -40, -63, -72, -88 })
                    yield return WifiLinkAdvisor.Advise(rssi, band, s).Advice;

        // Stream output downscale
        foreach (var platform in new[] { StreamingPlatform.Twitch, StreamingPlatform.YouTube, StreamingPlatform.Generic })
            foreach (var (h, f) in new[] { (1080, 60), (720, 30) })
                foreach (var budget in new[] { 1500, 4000, 9000 })
                    yield return StreamOutputDownscaleAdvisor.Advise(h, f, platform, budget).Advice;

        // Capacité mémoire
        foreach (var s in Scenarios)
            foreach (var bytes in new[] { 0L, Gib(4), Gib(8), Gib(16), Gib(32), Gib(64) })
                yield return MemoryCapacityAdvisor.Assess(bytes, s).Guidance;

        // Adéquation des cœurs CPU
        foreach (var s in Scenarios)
            foreach (var cores in new[] { 0, 2, 4, 6, 8, 16 })
                yield return CpuCoreAdvisor.Assess(cores, cores * 2, s).Guidance;

        // Capacité VRAM
        foreach (var res in new[] { TargetResolution.P1080, TargetResolution.P1440, TargetResolution.P2160, TargetResolution.Unknown })
            foreach (var bytes in new[] { 0L, Gib(2), Gib(4), Gib(8), Gib(12), Gib(16) })
                yield return VramCapacityAdvisor.Assess(bytes, res).Guidance;

        // Projection du bénéfice d'un nettoyage
        foreach (var (free, total, recl) in new[] { (5.0, 500.0, 80.0), (5.0, 500.0, 40.0), (5.0, 500.0, 3.0), (100.0, 500.0, 10.0), (50.0, 500.0, 40.0) })
            yield return CleanupBenefitProjector.Project(free, total, recl).Summary;

        // Synthèse de capacité matérielle
        foreach (var s in Scenarios)
        {
            var mem = MemoryCapacityAdvisor.Assess(Gib(8), s);
            var cpu = CpuCoreAdvisor.Assess(6, 12, s);
            var vram = VramCapacityAdvisor.Assess(Gib(8), TargetResolution.P1440);
            yield return HardwareCapacityReport.Evaluate(mem, cpu, vram).Summary;
        }

        // Adéquation de la fréquence d'écran
        foreach (var s in Scenarios)
            foreach (var hz in new[] { 0, 60, 75, 120, 144, 165, 240, 360 })
                yield return RefreshRateAdvisor.Assess(hz, s).Guidance;

        // Plan d'alimentation
        foreach (var s in Scenarios)
            foreach (var plan in new[] { PowerPlanKind.PowerSaver, PowerPlanKind.Balanced, PowerPlanKind.HighPerformance, PowerPlanKind.Ultimate, PowerPlanKind.Unknown })
                foreach (var battery in new[] { true, false })
                    yield return PowerPlanAdvisor.Assess(plan, s, battery).Guidance;

        // Synthèse de la chaîne d'entrée (résumé + actions)
        foreach (var poll in new[] { MousePollingVerdict.TooLow, MousePollingVerdict.Acceptable, MousePollingVerdict.Good, MousePollingVerdict.DiminishingReturns })
            foreach (var ptr in new[] { PointerPrecisionVerdict.AlreadyDisabled, PointerPrecisionVerdict.DisableRecommended, PointerPrecisionVerdict.OptionalPreference })
            {
                var report = InputLatencyReport.Evaluate(
                    new MouseInputAdvice(poll, 500, false, "x"),
                    new PointerPrecisionAdvice(ptr, false, "x"));
                yield return report.Summary;
                foreach (var action in report.Actions)
                    yield return action;
            }

        // Débit audio de streaming
        foreach (var content in new[] { AudioContentType.VoiceOnly, AudioContentType.GameAndVoice, AudioContentType.MusicFocused })
            foreach (var kbps in new[] { 48, 96, 128, 160, 256, 384 })
                yield return StreamAudioBitrateAdvisor.Assess(kbps, content).Guidance;

        // Support de stockage des jeux
        foreach (var media in new[] { "NVMe", "SSD", "HDD", "unspecified" })
            yield return GameDriveMediaAdvisor.Assess(media).Guidance;

        // Goulot GPU/CPU (note)
        foreach (var cap in new[] { true, false })
            foreach (var (cpu, gpu) in new[] { (50.0, 99.0), (90.0, 70.0), (40.0, 60.0), (95.0, 95.0) })
                yield return GpuCpuBoundAnalyzer.Assess(cpu, gpu, cap).Note;

        // Conflits d'overlays en jeu
        foreach (var procs in new[]
        {
            new[] { "valorant.exe" },
            new[] { "Discord.exe" },
            new[] { "RTSS.exe", "Discord.exe", "MSIAfterburner.exe" }
        })
            yield return OverlayConflictAdvisor.Assess(procs).Guidance;

        // Latence DPC
        foreach (var us in new[] { 120.0, 700.0, 1500.0, 5000.0, 0.0 })
            yield return DpcLatencyAdvisor.Assess(us).Advice;

        // Résolution du minuteur / horloge de plateforme
        foreach (var forced in new[] { true, false })
            foreach (var ms in new[] { 15.6, 1.0, 0.0 })
                yield return TimerResolutionAdvisor.Assess(ms, forced, UsageScenario.Competitive).Advice;

        // Mode audio exclusif / partagé
        foreach (var allowed in new[] { true, false })
            foreach (var sc in new[] { UsageScenario.Streaming, UsageScenario.Competitive, UsageScenario.General })
                yield return AudioExclusiveModeAdvisor.Advise(allowed, sc).Advice;

        // Raccourcis d'accessibilité interruptifs
        foreach (var (s, f, t) in new[] { (false, false, false), (true, false, false), (true, true, true) })
            yield return AccessibilityShortcutAdvisor.Assess(s, f, t).Advice;

        // Assistant de concentration (règle « quand je joue »)
        foreach (var on in new[] { true, false })
            foreach (var sc in new[] { UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.General })
                yield return FocusAssistAdvisor.Advise(on, sc).Advice;

        // Resizable BAR / Smart Access Memory
        foreach (var (gpu, en, ready) in new[] { (false, false, false), (true, true, true), (true, false, true), (true, false, false) })
            yield return ResizableBarAdvisor.Advise(gpu, en, ready).Advice;

        // Plage de couleurs de sortie
        foreach (var tv in new[] { true, false })
            foreach (var range in new[] { ColorOutputRange.Full, ColorOutputRange.Limited, ColorOutputRange.Unknown })
                yield return ColorRangeAdvisor.Assess(range, tv).Advice;

        // Overdrive / temps de réponse de l'écran
        foreach (var art in new[] { MotionArtifact.None, MotionArtifact.Ghosting, MotionArtifact.InverseGhosting, MotionArtifact.Unknown })
            yield return MonitorOverdriveAdvisor.Advise(art).Advice;

        // Strobe du rétroéclairage (ULMB/MBR/BFI)
        foreach (var sup in new[] { true, false })
            foreach (var vrr in new[] { true, false })
                foreach (var sc in new[] { UsageScenario.Competitive, UsageScenario.Mixed, UsageScenario.Streaming, UsageScenario.General })
                    yield return BacklightStrobingAdvisor.Advise(sup, vrr, sc).Advice;

        // Interruption Windows Update (heures d'activité)
        foreach (var active in new[] { true, false })
            foreach (var sc in new[] { UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed, UsageScenario.General })
                yield return WindowsUpdateInterruptionAdvisor.Advise(active, sc).Advice;

        // Bande passante du lien écran
        foreach (var link in new[] { DisplayLinkStandard.Hdmi14, DisplayLinkStandard.Hdmi20, DisplayLinkStandard.Hdmi21, DisplayLinkStandard.DisplayPort14, DisplayLinkStandard.Unknown })
            foreach (var (w, h, hz) in new[] { (3840, 2160, 144.0), (2560, 1440, 144.0), (1920, 1080, 240.0) })
                yield return DisplayLinkBandwidthAdvisor.Assess(w, h, hz, link).Advice;

        // Chaîne de latence locale (synthèse + actions)
        foreach (var input in new[] { InputReadiness.Ready, InputReadiness.NeedsAttention })
            foreach (var dpc in new[] { DpcLatencyVerdict.Good, DpcLatencyVerdict.Problematic, DpcLatencyVerdict.Unknown })
                foreach (var disp in new[] { RefreshAdequacy.Good, RefreshAdequacy.Low, RefreshAdequacy.Unknown })
                {
                    var chain = LocalLatencyChainReport.Compose(input, dpc, disp);
                    yield return chain.Summary;
                    foreach (var action in chain.Actions)
                        yield return action;
                }

        // Fraîcheur du point de restauration
        var now = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        foreach (var applying in new[] { true, false })
            foreach (var hoursAgo in new int?[] { null, 2, 48, 240 })
            {
                var last = hoursAgo is null ? (DateTimeOffset?)null : now.AddHours(-hoursAgo.Value);
                yield return RestorePointAdvisor.Assess(last, now, applying).Guidance;
            }

        // Fréquence d'échantillonnage audio
        var rateSets = new[]
        {
            Array.Empty<AudioEndpointFormat>(),
            new[] { new AudioEndpointFormat("S", AudioEndpointRole.Output, 48_000) },
            new[] { new AudioEndpointFormat("S", AudioEndpointRole.Output, 44_100) },
            new[]
            {
                new AudioEndpointFormat("S", AudioEndpointRole.Output, 44_100),
                new AudioEndpointFormat("M", AudioEndpointRole.CaptureMicrophone, 48_000)
            },
            new[]
            {
                new AudioEndpointFormat("S", AudioEndpointRole.Output, 44_100),
                new AudioEndpointFormat("M", AudioEndpointRole.CaptureMicrophone, 44_100)
            }
        };
        foreach (var s in Scenarios)
            foreach (var set in rateSets)
                yield return AudioSampleRateAdvisor.Advise(set, s).Advice;

        // Assistant Stockage (Storage Sense)
        foreach (var enabled in new[] { true, false })
            foreach (var cadence in new[] { StorageSenseCadence.Off, StorageSenseCadence.WhenLowOnDisk, StorageSenseCadence.Monthly })
                foreach (var temp in new[] { true, false })
                    foreach (var downloads in new[] { 0, 30 })
                        yield return StorageSenseAdvisor.Advise(
                            new StorageSenseConfig(enabled, cadence, temp, 30, downloads)).Advice;

        // Branche de pilote graphique (Game Ready / Studio)
        foreach (var nvidia in new[] { true, false })
            foreach (var driverBranch in new[] { DriverBranch.Unknown, DriverBranch.GameReady, DriverBranch.Studio })
                foreach (var s in Scenarios)
                    yield return DriverBranchAdvisor.Advise(nvidia, driverBranch, s).Advice;

        // Affinité CPU / cœurs hétérogènes
        foreach (var hybrid in new[] { true, false })
            foreach (var manual in new[] { true, false })
                yield return CpuAffinityAdvisor.Advise(hybrid, manual).Advice;

        // Optimisation de distribution (Delivery Optimization)
        foreach (var peering in new[]
                 {
                     DeliveryOptimizationPeering.Unknown, DeliveryOptimizationPeering.Off,
                     DeliveryOptimizationPeering.LanOnly, DeliveryOptimizationPeering.Internet
                 })
            foreach (var s in Scenarios)
                yield return DeliveryOptimizationAdvisor.Advise(peering, s).Advice;

        // HDR Windows
        foreach (var supports in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var s in Scenarios)
                    yield return HdrAdvisor.Advise(supports, enabled, s).Advice;

        // Son spatial (Windows Sonic / virtualiseur tiers)
        foreach (var headphones in new[] { true, false })
            foreach (var mode in new[]
                     {
                         SpatialAudioMode.Off, SpatialAudioMode.WindowsSonic,
                         SpatialAudioMode.ThirdPartyVirtualizer
                     })
                foreach (var s in Scenarios)
                    yield return SpatialAudioAdvisor.Advise(headphones, mode, s).Advice;

        // Intégrité de la mémoire (HVCI / VBS)
        foreach (var supports in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var s in Scenarios)
                    yield return MemoryIntegrityAdvisor.Advise(supports, enabled, s).Advice;

        // Démarrage rapide (fermeture hybride) — sans dépendance au scénario
        foreach (var enabled in new[] { true, false })
            foreach (var dualBoot in new[] { true, false })
                yield return FastStartupAdvisor.Advise(enabled, dualBoot).Advice;

        // Multi-Plane Overlay (MPO) — piloté par le symptôme, sans scénario
        foreach (var symptoms in new[] { true, false })
            foreach (var applied in new[] { true, false })
                yield return MultiPlaneOverlayAdvisor.Advise(symptoms, applied).Advice;

        // SysMain (ex-Superfetch) — anti-placebo, sans scénario
        foreach (var running in new[] { true, false })
            foreach (var ssd in new[] { true, false })
                foreach (var thrashing in new[] { true, false })
                    yield return SysMainAdvisor.Advise(running, ssd, thrashing).Advice;

        // Power Throttling (EcoQoS) — anti-placebo, sans scénario
        foreach (var disabled in new[] { true, false })
            foreach (var onBattery in new[] { true, false })
                yield return PowerThrottlingAdvisor.Advise(disabled, onBattery).Advice;

        // MMCSS SystemResponsiveness — anti-placebo, plage de valeurs
        foreach (var value in new[] { -5, 0, 10, 20, 50, 100, 200 })
            yield return MmcssResponsivenessAdvisor.Advise(value).Advice;

        // Indexation Windows Search — anti-placebo, sans scénario
        foreach (var running in new[] { true, false })
            foreach (var ssd in new[] { true, false })
                foreach (var thrashing in new[] { true, false })
                    yield return SearchIndexingAdvisor.Advise(running, ssd, thrashing).Advice;

        // Vitesse du pointeur (MouseSensitivity 1..20, 10 = 1:1) — plage + hors plage
        foreach (var value in new[] { -3, 0, 1, 5, 9, 10, 11, 15, 20, 21, 100 })
            yield return PointerSpeedAdvisor.Advise(value).Advice;

        // NetworkThrottlingIndex (MMCSS, défaut 10, désactivé 0xFFFFFFFF) — anti-placebo
        foreach (var value in new[] { -1L, 0L, 9L, 10L, 11L, 70L, 0xFFFFFFFEL, 0xFFFFFFFFL, 0x100000000L })
            yield return NetworkThrottlingIndexAdvisor.Advise(value).Advice;

        // Optimisation planifiée des lecteurs (TRIM/défrag) — anti-mythe, sans scénario
        foreach (var ssd in new[] { true, false })
            foreach (var scheduled in new[] { true, false })
                yield return StorageOptimizeAdvisor.Advise(ssd, scheduled).Advice;

        // Cache de shaders — dépannage honnête, sans scénario
        foreach (var stutter in new[] { true, false })
            foreach (var driverChange in new[] { true, false })
                yield return ShaderCacheAdvisor.Advise(stutter, driverChange).Advice;

        // Service de télémétrie (DiagTrack) — confidentialité, pas de perf
        foreach (var running in new[] { true, false })
            foreach (var privacy in new[] { true, false })
                yield return TelemetryServiceAdvisor.Advise(running, privacy).Advice;

        // Suspension sélective USB — piloté par le symptôme, sans scénario
        foreach (var enabled in new[] { true, false })
            foreach (var onBattery in new[] { true, false })
                foreach (var hiccups in new[] { true, false })
                    yield return UsbSelectiveSuspendAdvisor.Advise(enabled, onBattery, hiccups).Advice;

        // Parking des cœurs CPU — anti-placebo, sans scénario
        foreach (var disabled in new[] { true, false })
            foreach (var onBattery in new[] { true, false })
                yield return CoreParkingAdvisor.Advise(disabled, onBattery).Advice;

        // Résolution de rendu / mise à l'échelle — arbitrage netteté/cadence
        foreach (var below in new[] { true, false })
            foreach (var integer in new[] { true, false })
                yield return ResolutionScalingAdvisor.Advise(below, integer).Advice;

        // V-Sync (pilote) selon VRR + plafond — déchirure/latence, par scénario
        foreach (var vrr in new[] { true, false })
            foreach (var vsync in new[] { true, false })
                foreach (var capped in new[] { true, false })
                    foreach (var scenario in Scenarios)
                        yield return VSyncAdvisor.Advise(vrr, vsync, capped, scenario).Advice;

        // Optimisations pour les jeux fenêtrés — latence/VRR/confort, par scénario
        foreach (var available in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var scenario in Scenarios)
                    yield return WindowedGameOptimizationsAdvisor.Advise(available, enabled, scenario).Advice;

        // Préférence de GPU par application (double GPU) — vrai correctif, par scénario
        foreach (var hybrid in new[] { true, false })
            foreach (var assigned in new[] { true, false })
                foreach (var scenario in Scenarios)
                    yield return GpuPreferenceAdvisor.Advise(hybrid, assigned, scenario).Advice;

        // Atténuation audio de communication — mixage, pas perf, par scénario
        foreach (var mode in new[] { CommunicationsDuckingMode.ReduceBy80, CommunicationsDuckingMode.ReduceBy50,
                     CommunicationsDuckingMode.MuteOthers, CommunicationsDuckingMode.DoNothing })
            foreach (var scenario in Scenarios)
                yield return CommunicationsDuckingAdvisor.Advise(mode, scenario).Advice;

        // Win32PrioritySeparation — anti-placebo, sans scénario, sur valeurs représentatives
        foreach (var value in new[] { -1, 0, 21, 24, 38, 41, 63, 64, 255 })
            yield return Win32PrioritySeparationAdvisor.Advise(value).Advice;

        // Compression de la mémoire — anti-placebo, sans scénario
        foreach (var enabled in new[] { true, false })
            foreach (var ample in new[] { true, false })
                yield return MemoryCompressionAdvisor.Advise(enabled, ample).Advice;

        // Mise à l'échelle par reconstruction (DLSS/FSR/XeSS) — levier conditionnel, par scénario
        foreach (var supported in new[] { true, false })
            foreach (var gpuBound in new[] { true, false })
                foreach (var mode in new[] { UpscalingQualityMode.Off, UpscalingQualityMode.Quality,
                             UpscalingQualityMode.Balanced, UpscalingQualityMode.Performance,
                             UpscalingQualityMode.UltraPerformance })
                    foreach (var scenario in Scenarios)
                        yield return UpscalingAdvisor.Advise(supported, gpuBound, mode, scenario).Advice;

        // Génération d'images — levier avec contrepartie de latence, par scénario
        foreach (var supported in new[] { true, false })
            foreach (var baseOk in new[] { true, false })
                foreach (var enabled in new[] { true, false })
                    foreach (var scenario in Scenarios)
                        yield return FrameGenerationAdvisor.Advise(supported, baseOk, enabled, scenario).Advice;

        // IPv6 — anti-placebo, sans scénario
        foreach (var ipv6 in new[] { true, false })
            yield return Ipv6Advisor.Advise(ipv6).Advice;

        // Taux de scrutation clavier — anti-surcote, sans scénario
        foreach (var hz in new[] { -1, 0, 100, 125, 250, 500, 1000, 4000, 8000 })
            yield return KeyboardPollingAdvisor.Advise(hz).Advice;

        // Effets audio — préférence, par scénario
        foreach (var enabled in new[] { true, false })
            foreach (var scenario in Scenarios)
                yield return AudioEnhancementsAdvisor.Advise(enabled, scenario).Advice;

        // Filtrage de texture — anti-surcote, sans scénario
        foreach (var q in new[] { TextureFilteringQuality.HighQuality, TextureFilteringQuality.Quality,
                     TextureFilteringQuality.Performance, TextureFilteringQuality.HighPerformance })
            yield return TextureFilteringAdvisor.Advise(q).Advice;

        // Fast Sync / Enhanced Sync — déchirure/latence, par scénario
        foreach (var vrr in new[] { true, false })
            foreach (var headroom in new[] { true, false })
                foreach (var enabled in new[] { true, false })
                    foreach (var scenario in Scenarios)
                        yield return FastSyncAdvisor.Advise(vrr, headroom, enabled, scenario).Advice;

        // Profil mémoire XMP/EXPO — vrai levier, sans scénario
        foreach (var available in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                yield return MemoryProfileAdvisor.Advise(available, enabled).Advice;

        // SMT / Hyper-Threading — anti-placebo, sans scénario
        foreach (var smt in new[] { true, false })
            yield return SimultaneousMultithreadingAdvisor.Advise(smt).Advice;

        // Égaliseur de noirs — arbitrage de perception, par scénario
        foreach (var active in new[] { true, false })
            foreach (var scenario in Scenarios)
                yield return ShadowBoostAdvisor.Advise(active, scenario).Advice;

        // AMD Radeon Anti-Lag — latence, par scénario
        foreach (var amd in new[] { true, false })
            foreach (var gpuBound in new[] { true, false })
                foreach (var enabled in new[] { true, false })
                    foreach (var scenario in Scenarios)
                        yield return AmdAntiLagAdvisor.Advise(amd, gpuBound, enabled, scenario).Advice;

        // Mode faible latence de l'écran — latence d'affichage, par scénario
        foreach (var available in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var scenario in Scenarios)
                    yield return MonitorInputLagModeAdvisor.Advise(available, enabled, scenario).Advice;

        // Connexion manette — latence d'entrée, par scénario
        foreach (var connection in new[] { ControllerConnection.Wired, ControllerConnection.Dongle24Ghz,
                     ControllerConnection.Bluetooth })
            foreach (var scenario in Scenarios)
                yield return ControllerConnectionAdvisor.Advise(connection, scenario).Advice;

        // Connexion souris — latence d'entrée, par scénario
        foreach (var connection in new[] { MouseConnection.Wired, MouseConnection.Dongle24Ghz,
                     MouseConnection.Bluetooth })
            foreach (var scenario in Scenarios)
                yield return MouseConnectionAdvisor.Advise(connection, scenario).Advice;

        // Connexion clavier — latence d'entrée, par scénario
        foreach (var connection in new[] { KeyboardConnection.Wired, KeyboardConnection.Dongle24Ghz,
                     KeyboardConnection.Bluetooth })
            foreach (var scenario in Scenarios)
                yield return KeyboardConnectionAdvisor.Advise(connection, scenario).Advice;

        // Méthode de plafonnement des FPS — latence, jamais de cadence promise
        foreach (var inUse in new[] { true, false })
            foreach (var loc in new[] { FrameCapLocation.InGameLimiter, FrameCapLocation.ExternalLimiter,
                         FrameCapLocation.DriverLimiter })
                yield return FrameCapMethodAdvisor.Advise(inUse, loc).Advice;

        // Méthode de suppression d'arrière-plan (chroma key / IA) — charge & qualité, jamais de FPS
        foreach (var method in new[] { BackgroundRemovalMethod.None, BackgroundRemovalMethod.ChromaKeyWithScreen,
                     BackgroundRemovalMethod.ChromaKeyNoScreen, BackgroundRemovalMethod.AiSoftwareRemoval })
            foreach (var tight in new[] { true, false })
                yield return ChromaKeyAdvisor.Advise(method, tight).Advice;

        // Conversion SDR vers HDR (Auto HDR / RTX HDR) — qualité d'image, jamais de FPS
        foreach (var hdr in new[] { true, false })
            foreach (var conv in new[] { true, false })
                foreach (var wrong in new[] { true, false })
                    yield return AutoHdrAdvisor.Advise(hdr, conv, wrong).Advice;

        // Tampon de relecture logiciel (OBS) — commodité de fond, jamais de FPS
        foreach (var en in new[] { true, false })
            foreach (var used in new[] { true, false })
                foreach (var enc in new[] { true, false })
                    yield return ReplayBufferAdvisor.Advise(en, used, enc).Advice;

        // Gradation locale (local dimming / FALD) — contraste côté affichage, jamais de FPS
        foreach (var sup in new[] { true, false })
            foreach (var en in new[] { true, false })
                foreach (var scenario in Scenarios)
                    foreach (var sym in new[] { true, false })
                        yield return LocalDimmingAdvisor.Advise(sup, en, scenario, sym).Advice;

        // Sous-échantillonnage chroma — fidélité couleur / netteté du texte
        foreach (var format in new[] { ChromaFormat.Full444, ChromaFormat.Reduced422, ChromaFormat.Reduced420 })
            yield return ChromaSubsamplingAdvisor.Advise(format).Advice;

        // Profondeur de couleur — finesse des dégradés
        foreach (var bits in new[] { -1, 0, 6, 8, 10, 12 })
            foreach (var hdr in new[] { true, false })
                yield return ColorBitDepthAdvisor.Advise(bits, hdr).Advice;

        // C-States CPU — latence de réveil, par scénario
        foreach (var enabled in new[] { true, false })
            foreach (var spikes in new[] { true, false })
                foreach (var scenario in Scenarios)
                    yield return CpuCStatesAdvisor.Advise(enabled, spikes, scenario).Advice;

        // Trames géantes / MTU — débit LAN vs fiabilité
        foreach (var mtu in new[] { -1, 0, 1492, 1500, 4000, 9000 })
            foreach (var bulk in new[] { true, false })
                yield return JumboFramesAdvisor.Advise(mtu, bulk).Advice;

        // Contrôle du débit du flux — stabilité vs taille de fichier
        foreach (var mode in new[] { RateControlMode.Unknown, RateControlMode.Cbr, RateControlMode.Vbr,
                     RateControlMode.Cqp })
            foreach (var live in new[] { true, false })
                yield return StreamRateControlAdvisor.Advise(mode, live).Advice;

        // Relecture instantanée du pilote GPU — tâche de fond, par scénario
        foreach (var enabled in new[] { true, false })
            foreach (var used in new[] { true, false })
                foreach (var scenario in Scenarios)
                    yield return InstantReplayAdvisor.Advise(enabled, used, scenario).Advice;

        // Secure Boot côté jeu — compatibilité anti-triche, pas la cadence
        foreach (var enabled in new[] { true, false })
            foreach (var anticheat in new[] { true, false })
                foreach (var supported in new[] { true, false })
                    yield return SecureBootGamingAdvisor.Advise(enabled, anticheat, supported).Advice;

        // Commutateur MUX portable — latence/fonctions vs autonomie, par scénario
        foreach (var hasMux in new[] { true, false })
            foreach (var mode in new[] { MuxMode.Hybrid, MuxMode.Discrete })
                foreach (var ac in new[] { true, false })
                    foreach (var scenario in Scenarios)
                        yield return MuxSwitchAdvisor.Advise(hasMux, mode, ac, scenario).Advice;

        // Mise à l'échelle du bureau (DPI) — lisibilité, pas la cadence
        foreach (var scale in new[] { -1, 0, 50, 75, 100, 125, 150, 200, 300 })
            yield return DisplayScalingAdvisor.Advise(scale).Advice;

        // Lien PCIe du GPU — diagnostic de lien, pas une course à la génération
        foreach (var gen in new[] { -1, 0, 1, 2, 3, 4, 5 })
            foreach (var lanes in new[] { -1, 0, 1, 4, 8, 16 })
                yield return PcieLinkAdvisor.Advise(gen, lanes).Advice;

        // Suréchantillonnage (DSR/DLDSR/VSR) — compromis image/performance, par scénario
        foreach (var active in new[] { true, false })
            foreach (var headroom in new[] { true, false })
                foreach (var scenario in Scenarios)
                    yield return DownsamplingAdvisor.Advise(active, headroom, scenario).Advice;

        // Effets cosmétiques (flou, DoF, grain, aberration) — lisibilité et goût, pas la cadence
        foreach (var count in new[] { -1, 0, 1, 2, 3, 4 })
            foreach (var scenario in Scenarios)
                yield return VisualClarityEffectsAdvisor.Advise(count, scenario).Advice;

        // Préréglage d'encodage — qualité vs coût d'encodage, pas la cadence du jeu
        foreach (var kind in new[] { EncoderKind.Software, EncoderKind.Hardware })
            foreach (var preset in new[] { EncoderPresetSpeed.Fast, EncoderPresetSpeed.Balanced, EncoderPresetSpeed.Slow })
                foreach (var tight in new[] { true, false })
                    yield return EncoderPresetAdvisor.Advise(kind, preset, tight).Advice;

        // Suppression du bruit du micro — qualité de la voix vs coût, pas la cadence
        foreach (var method in new[] { NoiseSuppressionMethod.Off, NoiseSuppressionMethod.Light, NoiseSuppressionMethod.Heavy })
            foreach (var tight in new[] { true, false })
                foreach (var scenario in Scenarios)
                    yield return MicNoiseSuppressionAdvisor.Advise(method, tight, scenario).Advice;

        // Images B de l'encodeur — compression vs latence d'encodage, pas la cadence
        foreach (var b in new[] { -1, 0, 1, 2, 3, 4, 5, 8, 16 })
            foreach (var live in new[] { true, false })
                yield return BFramesAdvisor.Advise(b, live).Advice;

        // Effets visuels Windows — réactivité du bureau, pas la cadence en jeu
        foreach (var setting in new[] { VisualEffectsSetting.BestAppearance, VisualEffectsSetting.Balanced, VisualEffectsSetting.BestPerformance })
            foreach (var lowEnd in new[] { true, false })
                yield return WindowsVisualEffectsAdvisor.Advise(setting, lowEnd).Advice;

        // ASPM PCIe — compromis micro-latence / consommation, pas la cadence
        foreach (var setting in new[] { AspmSetting.Off, AspmSetting.Moderate, AspmSetting.Maximum })
            foreach (var ac in new[] { true, false })
                yield return PcieAspmAdvisor.Advise(setting, ac).Advice;

        // QoS/DSCP côté PC — latence/priorité de trafic, pas la cadence
        foreach (var configured in new[] { true, false })
            foreach (var honors in new[] { true, false })
                foreach (var congested in new[] { true, false })
                    yield return QosDscpAdvisor.Advise(configured, honors, congested).Advice;

        // Entrée brute (raw input) en jeu — cohérence de la visée, pas la cadence
        foreach (var available in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var scenario in Scenarios)
                    yield return RawInputAdvisor.Advise(available, enabled, scenario).Advice;

        // Bridage sRGB (gamme étendue) — fidélité des couleurs, pas la cadence
        foreach (var wide in new[] { true, false })
            foreach (var clamp in new[] { true, false })
                foreach (var hdr in new[] { true, false })
                    yield return SrgbClampAdvisor.Advise(wide, clamp, hdr).Advice;

        // DirectStorage — temps de chargement / saccades de streaming, pas la cadence
        foreach (var nvme in new[] { true, false })
            foreach (var supported in new[] { true, false })
                foreach (var drivers in new[] { true, false })
                    yield return DirectStorageAdvisor.Advise(nvme, supported, drivers).Advice;

        // Optimisations plein écran (FSO) — chemin de présentation, pas la cadence
        foreach (var disabled in new[] { true, false })
            foreach (var symptom in new[] { true, false })
                yield return FullscreenOptimizationsAdvisor.Advise(disabled, symptom).Advice;

        // Mode de mise à l'échelle de l'affichage — géométrie/netteté/latence, pas la cadence
        foreach (var native in new[] { true, false })
            foreach (var mode in new[] { DisplayScalingMode.AspectRatio, DisplayScalingMode.FullScreenStretch,
                         DisplayScalingMode.NoScalingCentered })
                foreach (var scenario in Scenarios)
                    yield return DisplayScalingModeAdvisor.Advise(native, mode, scenario).Advice;

        // Exclusion antivirus d'un dossier de jeu — chargement / E-S de fond, pas la cadence
        foreach (var av in new[] { true, false })
            foreach (var excluded in new[] { true, false })
                foreach (var stutter in new[] { true, false })
                    yield return AntivirusExclusionAdvisor.Advise(av, excluded, stutter).Advice;

        // Fréquence d'affichage sélectionnée vs max — fréquence d'affichage, pas la cadence rendue
        foreach (var max in new[] { 0, 60, 144, 240 })
            foreach (var selected in new[] { 0, 60, 144, 240 })
                yield return RefreshRateSelectionAdvisor.Advise(max, selected).Advice;

        // Second écran pendant le jeu — micro-saccades / usage GPU de fond, pas la cadence
        foreach (var present in new[] { true, false })
            foreach (var mismatch in new[] { true, false })
                foreach (var heavy in new[] { true, false })
                    foreach (var stutter in new[] { true, false })
                        yield return SecondaryMonitorAdvisor.Advise(present, mismatch, heavy, stutter).Advice;

        // Rollover clavier (anti-ghosting) — correction des appuis simultanés, pas la cadence
        foreach (var cap in new[] { KeyboardRolloverCapability.Nkro, KeyboardRolloverCapability.SixKeyRollover,
                     KeyboardRolloverCapability.Limited })
            foreach (var enabled in new[] { true, false })
                foreach (var ghosting in new[] { true, false })
                    yield return KeyboardRolloverAdvisor.Advise(cap, enabled, ghosting).Advice;

        // Port d'affichage (poste fixe, câble sur la carte mère) — câblage, pas de FPS chiffré
        foreach (var laptop in new[] { true, false })
            foreach (var dgpu in new[] { true, false })
                foreach (var integrated in new[] { true, false })
                    yield return DisplayOutputPortAdvisor.Advise(laptop, dgpu, integrated).Advice;

        // Partage de contrôleur USB — fiabilité entrée/audio/capture, pas la cadence
        foreach (var sharing in new[] { true, false })
            foreach (var symptom in new[] { true, false })
                yield return UsbControllerSharingAdvisor.Advise(sharing, symptom).Advice;

        // Surface de souris — précision de suivi de l'entrée, pas la cadence
        foreach (var suitable in new[] { true, false })
            foreach (var symptom in new[] { true, false })
                yield return MouseSurfaceAdvisor.Advise(suitable, symptom).Advice;

        // Connexion audio du casque — latence/qualité audio, pas la cadence
        foreach (var conn in new[] { AudioConnectionType.Wired, AudioConnectionType.Wireless24Ghz, AudioConnectionType.Bluetooth })
            foreach (var mic in new[] { true, false })
                foreach (var scenario in Scenarios)
                    yield return HeadsetAudioConnectionAdvisor.Advise(conn, mic, scenario).Advice;

        // Fond d'écran animé — usage GPU/CPU de fond, pas la cadence
        foreach (var active in new[] { true, false })
            foreach (var pauses in new[] { true, false })
                foreach (var secondMonitor in new[] { true, false })
                    yield return LiveWallpaperAdvisor.Advise(active, pauses, secondMonitor).Advice;

        // État minimal du processeur — gestion des fréquences, pas la cadence
        for (int pct = -5; pct <= 105; pct += 5)
            yield return MinimumProcessorStateAdvisor.Advise(pct).Advice;

        // État maximal du processeur — compromis performance/chaleur, pas de FPS chiffré
        foreach (var battery in new[] { true, false })
            for (int pct = -5; pct <= 105; pct += 5)
                yield return MaximumProcessorStateAdvisor.Advise(pct, battery).Advice;

        // Planification GPU accélérée (HAGS) — effet faible test-driven, pas de FPS garanti
        foreach (var supported in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var frameGen in new[] { true, false })
                    yield return GpuSchedulingAdvisor.Advise(supported, enabled, frameGen).Advice;

        // Surcadencement du taux de rafraîchissement — bénéfice marginal, dépend du test de saut d'image
        foreach (var applied in new[] { true, false })
            foreach (FrameSkipTestStatus status in Enum.GetValues(typeof(FrameSkipTestStatus)))
                yield return MonitorRefreshOverclockAdvisor.Advise(applied, status).Advice;

        // Entretien anti-marquage OLED — longévité de la dalle, pas de performance
        foreach (var oled in new[] { true, false })
            foreach (var maint in new[] { true, false })
                foreach (var min in new[] { true, false })
                    yield return OledBurnInCareAdvisor.Advise(oled, maint, min).Advice;

        // Scintillement VRR — la parade plafonne la fréquence d'images, aucune promesse de FPS
        foreach (var vrr in new[] { true, false })
            foreach (var flicker in new[] { true, false })
                foreach (var capped in new[] { true, false })
                    yield return VrrFlickerAdvisor.Advise(vrr, flicker, capped).Advice;

        // Zone morte de la manette — précision d'entrée, pas de cadence
        foreach (var drift in new[] { true, false })
            foreach (var sluggish in new[] { true, false })
                yield return ControllerDeadzoneAdvisor.Advise(drift, sluggish).Advice;

        // SOCD / « Snap Tap » — intégrité (risque de bannissement), jamais une promesse de FPS
        foreach (var enabled in new[] { true, false })
            foreach (SocdGamePolicy policy in Enum.GetValues(typeof(SocdGamePolicy)))
                yield return SnapTapSocdAdvisor.Advise(enabled, policy).Advice;

        // Verrouillage de la touche Windows — confort/anti-interruption, pas de cadence
        foreach (var accidental in new[] { true, false })
            foreach (var gameMode in new[] { true, false })
                foreach (var locked in new[] { true, false })
                    yield return WindowsKeyLockAdvisor.Advise(accidental, gameMode, locked).Advice;

        // Undervolting — aide seulement si limité thermiquement, jamais une promesse de FPS
        foreach (var throttling in new[] { true, false })
            foreach (var applied in new[] { true, false })
                foreach (var tested in new[] { true, false })
                    yield return UndervoltAdvisor.Advise(throttling, applied, tested).Advice;

        // Courbe de ventilation — arbitrage refroidissement/bruit, jamais une promesse de FPS
        foreach (var throttling in new[] { true, false })
            foreach (var loud in new[] { true, false })
                yield return FanCurveAdvisor.Advise(throttling, loud).Advice;

        // Palier DPI de la souris — anti-placebo, précision de visée, pas de cadence
        foreach (var modern in new[] { true, false })
            foreach (var nativeStep in new[] { true, false })
                yield return MouseDpiStepAdvisor.Advise(modern, nativeStep).Advice;

        // Distance de décollement (LOD) — constance du suivi, pas de cadence
        foreach (var jumps in new[] { true, false })
            foreach (var cutsout in new[] { true, false })
                yield return MouseLiftOffDistanceAdvisor.Advise(jumps, cutsout).Advice;

        // Point d'actionnement / Rapid Trigger — ressenti d'entrée, pas de cadence
        foreach (var hall in new[] { true, false })
            foreach (var accidental in new[] { true, false })
                foreach (var rapid in new[] { true, false })
                    yield return KeyboardActuationAdvisor.Advise(hall, accidental, rapid).Advice;

        // Options de lancement — anti-placebo, jamais de cadence
        foreach (var priority in new[] { true, false })
            foreach (var behavior in new[] { true, false })
                yield return LaunchOptionsAdvisor.Advise(priority, behavior).Advice;

        // Overclock GPU — anti-overhype, jamais de cadence
        foreach (var applied in new[] { true, false })
            foreach (var tested in new[] { true, false })
                yield return GpuOverclockAdvisor.Advise(applied, tested).Advice;

        // Pâte thermique — maintenance, restaure le refroidissement, jamais de cadence
        foreach (var throttling in new[] { true, false })
            foreach (var old in new[] { true, false })
                foreach (var ruledOut in new[] { true, false })
                    yield return ThermalPasteAdvisor.Advise(throttling, old, ruledOut).Advice;

        // Flux d'air / poussière — cause la moins chère, jamais de cadence
        foreach (var throttling in new[] { true, false })
            foreach (var dust in new[] { true, false })
                foreach (var obstructed in new[] { true, false })
                    yield return CaseAirflowAdvisor.Advise(throttling, dust, obstructed).Advice;

        // Adéquation de l'alimentation (PSU) — jamais de cadence
        foreach (var instability in new[] { true, false })
            foreach (var meets in new[] { true, false })
                yield return PsuAdequacyAdvisor.Advise(instability, meets).Advice;

        // Qualité du câble d'affichage — restaure le signal, jamais de cadence
        foreach (var issues in new[] { true, false })
            foreach (var certified in new[] { true, false })
                yield return DisplayCableAdvisor.Advise(issues, certified).Advice;

        // Mise à l'échelle entière — clarté/préférence, jamais de cadence
        foreach (var below in new[] { true, false })
            foreach (var divisor in new[] { true, false })
                foreach (var enabled in new[] { true, false })
                    yield return IntegerScalingAdvisor.Advise(below, divisor, enabled).Advice;

        // Type de NAT — connectivité, jamais de cadence
        foreach (var nat in new[] { NatType.Open, NatType.Moderate, NatType.Strict, NatType.Unknown })
            foreach (var issues in new[] { true, false })
                yield return NatTypeAdvisor.Advise(nat, issues).Advice;

        // Choix de la région / du serveur — ping, jamais de cadence
        foreach (var highPing in new[] { true, false })
            foreach (var nearest in new[] { true, false })
                yield return ServerRegionAdvisor.Advise(highPing, nearest).Advice;

        // Anti-rebond (debounce) de la souris — latence/fiabilité du clic, jamais de cadence
        foreach (var chatter in new[] { true, false })
            foreach (var wantsLatency in new[] { true, false })
                yield return MouseDebounceAdvisor.Advise(chatter, wantsLatency).Advice;

        // Snapping d'angle / lissage de la souris — fidélité de l'entrée, jamais de cadence
        foreach (var snap in new[] { true, false })
            foreach (var smooth in new[] { true, false })
                yield return AngleSnappingAdvisor.Advise(snap, smooth).Advice;

        // Cache d'écriture du disque — débit d'écriture / sécurité, jamais de cadence
        foreach (var caching in new[] { true, false })
            foreach (var flushingDisabled in new[] { true, false })
                foreach (var backup in new[] { true, false })
                    yield return WriteCachingAdvisor.Advise(caching, flushingDisabled, backup).Advice;

        // Anticrénelage — arbitrage netteté/performance, jamais de cadence chiffrée
        foreach (AntiAliasingMethod aaMethod in System.Enum.GetValues(typeof(AntiAliasingMethod)))
            foreach (var gpuBound in new[] { true, false })
                yield return AntiAliasingAdvisor.Advise(aaMethod, gpuBound).Advice;

        // Lancer de rayons — arbitrage qualité/coût, jamais de cadence chiffrée
        foreach (var supported in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var gpuBound in new[] { true, false })
                    foreach (UsageScenario rtScenario in System.Enum.GetValues(typeof(UsageScenario)))
                        yield return RayTracingAdvisor.Advise(supported, enabled, gpuBound, rtScenario).Advice;

        // Qualité des ombres — arbitrage qualité/coût, jamais de cadence chiffrée
        foreach (ShadowQualityLevel shLevel in System.Enum.GetValues(typeof(ShadowQualityLevel)))
            foreach (var gpuBound in new[] { true, false })
                yield return ShadowQualityAdvisor.Advise(shLevel, gpuBound).Advice;

        // Occlusion ambiante — arbitrage relief/coût, jamais de cadence chiffrée
        foreach (AmbientOcclusionMethod aoMethod in System.Enum.GetValues(typeof(AmbientOcclusionMethod)))
            foreach (var gpuBound in new[] { true, false })
                yield return AmbientOcclusionAdvisor.Advise(aoMethod, gpuBound).Advice;

        // Qualité des textures — dépend de la VRAM, jamais de cadence
        foreach (var vramLimited in new[] { true, false })
            foreach (var atMax in new[] { true, false })
                yield return TextureQualityAdvisor.Advise(vramLimited, atMax).Advice;

        // Distance d'affichage — levier CPU, jamais de cadence chiffrée
        foreach (var cpuBound in new[] { true, false })
            foreach (var atMaxDist in new[] { true, false })
                foreach (var competitive in new[] { true, false })
                    yield return DrawDistanceAdvisor.Advise(cpuBound, atMaxDist, competitive).Advice;

        // Réflexions — levier GPU de coût moyen, jamais de cadence chiffrée
        foreach (ReflectionsMethod reflMethod in System.Enum.GetValues(typeof(ReflectionsMethod)))
            foreach (var gpuBound in new[] { true, false })
                yield return ReflectionsAdvisor.Advise(reflMethod, gpuBound).Advice;

        // Effets volumétriques — gros levier GPU, jamais de cadence chiffrée
        foreach (VolumetricQuality volQuality in System.Enum.GetValues(typeof(VolumetricQuality)))
            foreach (var gpuBound in new[] { true, false })
                yield return VolumetricEffectsAdvisor.Advise(volQuality, gpuBound).Advice;

        // Tessellation — plafond pilote ciblé, jamais de cadence chiffrée
        foreach (TessellationDriverMode tessMode in System.Enum.GetValues(typeof(TessellationDriverMode)))
            foreach (var gpuBound in new[] { true, false })
                foreach (var over in new[] { true, false })
                    yield return TessellationAdvisor.Advise(tessMode, gpuBound, over).Advice;

        // Bloom / lens flare — clarté cosmétique, jamais de cadence chiffrée
        foreach (var bloom in new[] { true, false })
            foreach (var lensFlare in new[] { true, false })
                foreach (var clarity in new[] { true, false })
                    yield return BloomLensFlareAdvisor.Advise(bloom, lensFlare, clarity).Advice;

        // RSS (carte réseau) — traitement des paquets, jamais de cadence
        foreach (var supported in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                yield return ReceiveSideScalingAdvisor.Advise(supported, enabled).Advice;

        // Périphérique de communication par défaut — routage audio, jamais de cadence
        foreach (var same in new[] { true, false })
            foreach (var intentional in new[] { true, false })
                yield return DefaultCommunicationDeviceAdvisor.Advise(same, intentional).Advice;

        // Atténuations CPU — arbitrage sécurité/performance, jamais de cadence
        foreach (var disabled in new[] { true, false })
            foreach (var modern in new[] { true, false })
                yield return CpuMitigationsAdvisor.Advise(disabled, modern).Advice;

        // Synchronisation cloud — activité de fond, jamais de cadence
        foreach (var running in new[] { true, false })
            foreach (var large in new[] { true, false })
                foreach (var comp in new[] { true, false })
                    yield return CloudSyncAdvisor.Advise(running, large, comp).Advice;

        // Vibrance numérique — visibilité/préférence, jamais de cadence
        foreach (VibranceSetting vibrance in System.Enum.GetValues(typeof(VibranceSetting)))
            foreach (var competitive in new[] { true, false })
                yield return DigitalVibranceAdvisor.Advise(vibrance, competitive).Advice;

        // Mode MSI — latence DPC, jamais de cadence
        foreach (var msi in new[] { true, false })
            foreach (var symptom in new[] { true, false })
                yield return MsiModeAdvisor.Advise(msi, symptom).Advice;

        // Volet de widgets — confort / activité de fond, jamais de cadence
        foreach (var enabled in new[] { true, false })
            foreach (var uses in new[] { true, false })
                foreach (var hover in new[] { true, false })
                    yield return WidgetsBoardAdvisor.Advise(enabled, uses, hover).Advice;

        // Curseur de mode d'alimentation — biais énergétique, jamais de cadence
        foreach (var slider in new[] { true, false })
            foreach (WindowsPowerMode setting in System.Enum.GetValues(typeof(WindowsPowerMode)))
                foreach (var ac in new[] { true, false })
                    foreach (var laptop in new[] { true, false })
                        yield return PowerModeSliderAdvisor.Advise(slider, setting, ac, laptop).Advice;

        // Renforcement de netteté — piqué perçu, jamais de cadence
        foreach (var enabled in new[] { true, false })
            foreach (var upscale in new[] { true, false })
                foreach (var over in new[] { true, false })
                    yield return ImageSharpeningAdvisor.Advise(enabled, upscale, over).Advice;

        // Éclairage nocturne — confort / justesse des couleurs, jamais de cadence
        foreach (var on in new[] { true, false })
            foreach (var colorAccuracy in new[] { true, false })
                yield return NightLightAdvisor.Advise(on, colorAccuracy).Advice;

        // Autotuning TCP — débit, jamais de cadence ni de ping
        foreach (TcpAutotuningLevel level in System.Enum.GetValues(typeof(TcpAutotuningLevel)))
            foreach (var broken in new[] { true, false })
                yield return TcpAutotuningAdvisor.Advise(level, broken).Advice;

        // Optimisation des threads du pilote — Auto gère le multithread, jamais de cadence
        foreach (ThreadedOptimizationSetting setting in
                 System.Enum.GetValues(typeof(ThreadedOptimizationSetting)))
            foreach (var troubleshoot in new[] { true, false })
                yield return ThreadedOptimizationAdvisor.Advise(setting, troubleshoot).Advice;

        // Profondeur de bits audio — choix de format, jamais de cadence
        foreach (AudioBitDepth depth in System.Enum.GetValues(typeof(AudioBitDepth)))
            foreach (var glitches in new[] { true, false })
                yield return AudioBitDepthAdvisor.Advise(depth, glitches).Advice;

        // Champ de vision (FOV) — préférence au coût mineur, jamais de cadence
        foreach (UsageScenario scenario in System.Enum.GetValues(typeof(UsageScenario)))
            foreach (var bothers in new[] { true, false })
                foreach (var limited in new[] { true, false })
                    yield return FieldOfViewAdvisor.Advise(scenario, bothers, limited).Advice;

        // Ombrage à taux variable (VRS) — levier de temps GPU, jamais de cadence promise
        foreach (VrsSetting setting in System.Enum.GetValues(typeof(VrsSetting)))
            foreach (var bound in new[] { true, false })
                foreach (var artifacts in new[] { true, false })
                    yield return VariableRateShadingAdvisor.Advise(setting, bound, artifacts).Advice;

        // Qualité des particules / effets — levier GPU des scènes chargées, jamais de cadence promise
        foreach (ParticleQualityLevel level in System.Enum.GetValues(typeof(ParticleQualityLevel)))
            foreach (var bound in new[] { true, false })
                foreach (UsageScenario scenario in System.Enum.GetValues(typeof(UsageScenario)))
                    yield return ParticleQualityAdvisor.Advise(level, bound, scenario).Advice;

        // Qualité de la végétation / du feuillage — levier des mondes ouverts, jamais de cadence promise
        foreach (FoliageQualityLevel level in System.Enum.GetValues(typeof(FoliageQualityLevel)))
            foreach (var bound in new[] { true, false })
                foreach (UsageScenario scenario in System.Enum.GetValues(typeof(UsageScenario)))
                    yield return FoliageQualityAdvisor.Advise(level, bound, scenario).Advice;

        // Densité de foule / PNJ — levier CPU des scènes peuplées, jamais de cadence promise
        foreach (CrowdDensityLevel level in System.Enum.GetValues(typeof(CrowdDensityLevel)))
            foreach (var cpuBound in new[] { true, false })
                yield return CrowdDensityAdvisor.Advise(level, cpuBound).Advice;

        // Qualité de l'eau — levier GPU des scènes d'eau, jamais de cadence promise
        foreach (WaterQualityLevel level in System.Enum.GetValues(typeof(WaterQualityLevel)))
            foreach (var gpuBound in new[] { true, false })
                yield return WaterQualityAdvisor.Advise(level, gpuBound).Advice;

        // Qualité des cheveux — levier GPU des scènes à personnages, jamais de cadence promise
        foreach (HairQualityLevel level in System.Enum.GetValues(typeof(HairQualityLevel)))
            foreach (var gpuBound in new[] { true, false })
                yield return HairQualityAdvisor.Advise(level, gpuBound).Advice;

        // Qualité de la physique — levier CPU/GPU des scènes de destruction, jamais de cadence promise
        foreach (PhysicsQualityLevel level in System.Enum.GetValues(typeof(PhysicsQualityLevel)))
            foreach (var cpuBound in new[] { true, false })
                foreach (var gpuPhysics in new[] { true, false })
                    yield return PhysicsQualityAdvisor.Advise(level, cpuBound, gpuPhysics).Advice;

        // Accélération matérielle des applications — anti-placebo, jamais de cadence promise
        foreach (var enabled in new[] { true, false })
            foreach (var conflict in new[] { true, false })
                yield return HardwareAccelerationAdvisor.Advise(enabled, conflict).Advice;

        // Cadence du flux diffusé — qualité du flux, jamais de cadence JEU promise
        foreach (StreamFrameRate rate in System.Enum.GetValues(typeof(StreamFrameRate)))
            foreach (var fast in new[] { true, false })
                foreach (var starved in new[] { true, false })
                    yield return StreamFrameRateAdvisor.Advise(rate, fast, starved).Advice;

        // Precision Boost Overdrive / Curve Optimizer — réglage avancé, jamais de cadence promise
        foreach (PboState state in System.Enum.GetValues(typeof(PboState)))
            foreach (var cooling in new[] { true, false })
                foreach (var validated in new[] { true, false })
                    yield return PrecisionBoostOverdriveAdvisor.Advise(state, cooling, validated).Advice;

        // Capture webcam (source distincte) — coût USB/CPU, jamais de cadence JEU promise
        foreach (WebcamOutputLevel level in System.Enum.GetValues(typeof(WebcamOutputLevel)))
            foreach (var sixty in new[] { true, false })
                foreach (var prominent in new[] { true, false })
                    yield return WebcamCaptureAdvisor.Advise(level, sixty, prominent).Advice;

        // Steam Input (couche logicielle de remappage) — latence d'entrée/compat, jamais de cadence promise
        foreach (var enabled in new[] { true, false })
            foreach (var native in new[] { true, false })
                foreach (var needs in new[] { true, false })
                    yield return SteamInputAdvisor.Advise(enabled, native, needs).Advice;

        // Méthode de capture du logiciel de diffusion — efficacité/fiabilité, jamais de cadence promise
        foreach (StreamCaptureMethod method in System.Enum.GetValues(typeof(StreamCaptureMethod)))
            foreach (var needsMore in new[] { true, false })
                foreach (var hook in new[] { true, false })
                    yield return StreamCaptureMethodAdvisor.Advise(method, needsMore, hook).Advice;

        // Sources navigateur du logiciel de diffusion — surcharge CPU/GPU, jamais de cadence promise
        foreach (var has in new[] { true, false })
            foreach (var highFps in new[] { true, false })
                foreach (var inactive in new[] { true, false })
                    yield return BrowserSourceAdvisor.Advise(has, highFps, inactive).Advice;

        // Porte de bruit du micro — clarté de la voix, jamais de cadence promise
        foreach (var enabled in new[] { true, false })
            foreach (var bleed in new[] { true, false })
                foreach (var clip in new[] { true, false })
                    yield return MicNoiseGateAdvisor.Advise(enabled, bleed, clip).Advice;

        // Compresseur du micro — constance de la voix, jamais de cadence promise
        foreach (var enabled in new[] { true, false })
            foreach (var inconsistent in new[] { true, false })
                foreach (var pumping in new[] { true, false })
                    yield return MicCompressorAdvisor.Advise(enabled, inconsistent, pumping).Advice;

        // Limiteur du micro — protection contre la distorsion, jamais de cadence promise
        foreach (var enabled in new[] { true, false })
            foreach (var clipping in new[] { true, false })
                foreach (var squashing in new[] { true, false })
                    yield return MicLimiterAdvisor.Advise(enabled, clipping, squashing).Advice;

        // Écoute de contrôle du micro — confort de réglage, jamais de cadence promise
        foreach (var enabled in new[] { true, false })
            foreach (var headphones in new[] { true, false })
                foreach (var echo in new[] { true, false })
                    yield return MicMonitoringAdvisor.Advise(enabled, headphones, echo).Advice;

        // Downmix mono du micro — clarté de la voix, jamais de cadence promise
        foreach (var stereo in new[] { true, false })
            foreach (var genuineStereo in new[] { true, false })
                foreach (var imbalanced in new[] { true, false })
                    yield return MicMonoDownmixAdvisor.Advise(stereo, genuineStereo, imbalanced).Advice;

        // Mode d'activation du micro — confidentialité des communications, jamais de cadence promise
        foreach (var vad in new[] { true, false })
            foreach (var concern in new[] { true, false })
                foreach (var spareKey in new[] { true, false })
                    yield return MicActivationModeAdvisor.Advise(vad, concern, spareKey).Advice;

        // Rendu de l'aperçu du logiciel de diffusion — coût GPU au rendu, jamais de cadence promise
        foreach (var tight in new[] { true, false })
            foreach (var studio in new[] { true, false })
                foreach (var forgo in new[] { true, false })
                    yield return StreamPreviewRenderAdvisor.Advise(tight, studio, forgo).Advice;

        // Choix du moteur d'encodage — libère du CPU, jamais de cadence promise
        foreach (var hw in new[] { true, false })
            foreach (var x264 in new[] { true, false })
                foreach (var tight in new[] { true, false })
                    foreach (var dedicated in new[] { true, false })
                        yield return EncoderSelectionAdvisor.Advise(hw, x264, tight, dedicated).Advice;

        // Choix du serveur d'ingestion — réduit les images perdues, jamais de cadence promise
        foreach (var drops in new[] { true, false })
            foreach (var pinned in new[] { true, false })
                foreach (var tested in new[] { true, false })
                    yield return IngestServerAdvisor.Advise(drops, pinned, tested).Advice;

        // Délai de diffusion — protection anti-sniping vs interactivité, jamais de cadence promise
        foreach (var sniping in new[] { true, false })
            foreach (var delay in new[] { true, false })
                foreach (var interactive in new[] { true, false })
                    yield return StreamDelayAdvisor.Advise(sniping, delay, interactive).Advice;

        // Mode de latence de la plateforme — expérience spectateur, jamais de cadence promise
        foreach (var on in new[] { true, false })
            foreach (var interaction in new[] { true, false })
                foreach (var buffering in new[] { true, false })
                    yield return StreamLatencyModeAdvisor.Advise(on, interaction, buffering).Advice;

        // Fréquences multi-écrans discordantes — régularité d'affichage, jamais de cadence promise
        foreach (var multi in new[] { true, false })
            foreach (var differ in new[] { true, false })
                foreach (var stutter in new[] { true, false })
                    yield return MixedRefreshRateAdvisor.Advise(multi, differ, stutter).Advice;

        // Suite logicielle de périphériques en tâche de fond — anti-hype, jamais de cadence promise
        foreach (var running in new[] { true, false })
            foreach (var relied in new[] { true, false })
                foreach (var tight in new[] { true, false })
                    yield return PeripheralSoftwareOverheadAdvisor.Advise(running, relied, tight).Advice;

        // Taille du tampon audio — latence/propreté audio, jamais de cadence promise
        foreach (var adjustable in new[] { true, false })
            foreach (var crackle in new[] { true, false })
                foreach (var latency in new[] { true, false })
                    yield return AudioBufferSizeAdvisor.Advise(adjustable, crackle, latency).Advice;

        // Voie d'affichage d'une source capturée — latence d'entrée, jamais de cadence promise
        foreach (var card in new[] { true, false })
            foreach (var preview in new[] { true, false })
                foreach (var passthrough in new[] { true, false })
                    yield return CaptureCardPassthroughAdvisor.Advise(card, preview, passthrough).Advice;
    }

    private static long Gib(double g) => (long)(g * 1024d * 1024d * 1024d);

    [Fact]
    public void No_guided_advisor_promises_an_fps_figure()
    {
        foreach (var advice in AllGuidedAdvice())
        {
            Assert.False(string.IsNullOrWhiteSpace(advice));
            // On montre le texte fautif en cas d'échec.
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS détectée : « {advice} »");
        }
    }
}
