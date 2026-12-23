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
    }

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
