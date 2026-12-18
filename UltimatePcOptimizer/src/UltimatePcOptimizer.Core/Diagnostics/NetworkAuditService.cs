using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Measures network quality against identified servers and turns the measurements
/// into explainable findings (spec fiches 81/84/86). Documented method: N ICMP
/// echoes per target, jitter = mean absolute consecutive RTT difference, loss =
/// unanswered/sent. Nothing here changes any setting; router help stays guided
/// (fiche 89), so this service only measures and reports.
/// </summary>
public sealed class NetworkAuditService
{
    private readonly INetworkProbe _probe;

    /// <summary>Default, named measurement targets (public resolvers — stable and documented).</summary>
    public static readonly IReadOnlyList<ProbeTarget> DefaultTargets = new[]
    {
        new ProbeTarget("Cloudflare DNS", "1.1.1.1"),
        new ProbeTarget("Google DNS", "8.8.8.8"),
    };

    // Thresholds for findings (documented, conservative).
    public const double HighLatencyMs = 80;
    public const double HighJitterMs = 15;
    public const double PacketLossPercent = 2;
    public const double SlowDnsMs = 200;

    public NetworkAuditService(INetworkProbe probe) => _probe = probe;

    public async Task<(NetworkDiagnostics Diagnostics, IReadOnlyList<AuditFinding> Findings)> RunAsync(
        IReadOnlyList<ProbeTarget>? targets = null,
        int pingCount = 10,
        int timeoutMs = 1000,
        IProgress<string>? progress = null,
        CancellationToken ct = default)
    {
        targets ??= DefaultTargets;
        var pings = new List<PingResult>();
        var dns = new List<DnsResult>();

        foreach (var t in targets)
        {
            ct.ThrowIfCancellationRequested();
            progress?.Report($"Mesure vers {t.Name} ({t.Host})…");
            pings.Add(await _probe.PingAsync(t.Host, pingCount, timeoutMs, ct).ConfigureAwait(false));
        }

        foreach (var host in new[] { "cloudflare.com", "google.com" })
        {
            ct.ThrowIfCancellationRequested();
            progress?.Report($"Résolution DNS de {host}…");
            dns.Add(await _probe.ResolveAsync(host, ct).ConfigureAwait(false));
        }

        var diagnostics = new NetworkDiagnostics(
            DateTimeOffset.UtcNow,
            $"{pingCount} echos ICMP/cible, timeout {timeoutMs} ms ; jitter = écart absolu moyen entre RTT consécutifs",
            pings, dns);

        return (diagnostics, BuildFindings(diagnostics));
    }

    /// <summary>Default download URL used to saturate the link for the bufferbloat test (fiche 85).</summary>
    public const string DefaultLoadUrl = "https://speed.cloudflare.com/__down?bytes=100000000";

    /// <summary>
    /// Measures latency idle vs under download load against one target and grades
    /// bufferbloat (spec fiche 85). Returns the result and an explaining finding.
    /// </summary>
    public async Task<(BufferbloatResult Result, AuditFinding Finding)> RunBufferbloatAsync(
        string host = "1.1.1.1",
        string? loadUrl = null,
        int pingCount = 10,
        int timeoutMs = 1000,
        IProgress<string>? progress = null,
        CancellationToken ct = default)
    {
        progress?.Report("Mesure de la latence à vide…");
        var idle = await _probe.PingAsync(host, pingCount, timeoutMs, ct).ConfigureAwait(false);

        progress?.Report("Mesure de la latence sous charge…");
        var loaded = await _probe.PingUnderLoadAsync(host, pingCount, timeoutMs, loadUrl ?? DefaultLoadUrl, ct)
            .ConfigureAwait(false);

        var result = BufferbloatGrader.Grade(idle.AverageMs, loaded.AverageMs);
        return (result, BuildBufferbloatFinding(result));
    }

    /// <summary>Builds the bufferbloat finding from a graded result. Pure — unit-testable.</summary>
    public static AuditFinding BuildBufferbloatFinding(BufferbloatResult r)
    {
        var (status, category) = r.Grade switch
        {
            BufferbloatGrade.A => (FindingStatus.Normal, FindingCategory.Informational),
            BufferbloatGrade.B => (FindingStatus.ToVerify, FindingCategory.SafeTuning),
            _ => (FindingStatus.Probable, FindingCategory.Stability)
        };
        return new AuditFinding(
            "NET.BUFFERBLOAT",
            $"Bufferbloat : note {r.Grade} (+{r.IncreaseMs:F0} ms sous charge)",
            $"Latence à vide {r.IdleMs:F0} ms, sous charge {r.LoadedMs:F0} ms. " +
            (r.Grade <= BufferbloatGrade.B
                ? "La latence reste stable quand la ligne est chargée : bon pour le jeu + streaming."
                : "La latence grimpe nettement quand la ligne est saturée (téléversement/téléchargement), " +
                  "ce qui provoque des à-coups en jeu pendant un stream ou un téléchargement. " +
                  "Activer SQM/QoS sur le routeur (assistance guidée) réduit ce phénomène."),
            status, category,
            new[] { "Ping à vide vs sous charge (méthode documentée)" });
    }

    /// <summary>Derives findings from a diagnostics snapshot. Pure — easy to unit-test.</summary>
    public static IReadOnlyList<AuditFinding> BuildFindings(NetworkDiagnostics d)
    {
        var findings = new List<AuditFinding>();

        foreach (var p in d.Pings)
        {
            var src = new[] { $"Ping {p.Host} ({p.Received}/{p.Sent})" };

            if (p.Received == 0)
            {
                findings.Add(new AuditFinding($"NET.UNREACHABLE.{p.Host}",
                    $"{p.Host} injoignable",
                    "Aucune réponse. Le pare-feu peut bloquer l'ICMP, ou la connexion est coupée.",
                    FindingStatus.ToVerify, FindingCategory.Informational, src));
                continue;
            }

            if (p.LossPercent >= PacketLossPercent)
                findings.Add(new AuditFinding($"NET.LOSS.{p.Host}",
                    $"Pertes de paquets vers {p.Host} : {p.LossPercent:F0} %",
                    "Des pertes provoquent des pics de latence et des décrochages en jeu/stream. " +
                    "Vérifiez le câblage, le Wi-Fi et la saturation de la ligne.",
                    FindingStatus.Confirmed, FindingCategory.Stability, src));

            if (p.AverageMs >= HighLatencyMs)
                findings.Add(new AuditFinding($"NET.LATENCY.{p.Host}",
                    $"Latence élevée vers {p.Host} : {p.AverageMs:F0} ms",
                    "Une latence élevée augmente le ping ressenti. Elle dépend de la distance au serveur, " +
                    "du support (Wi-Fi vs Ethernet) et de la charge de la ligne.",
                    FindingStatus.Probable, FindingCategory.Bottleneck, src));

            if (p.JitterMs >= HighJitterMs)
                findings.Add(new AuditFinding($"NET.JITTER.{p.Host}",
                    $"Gigue élevée vers {p.Host} : {p.JitterMs:F0} ms",
                    "Une gigue élevée rend la latence irrégulière, ce qui nuit plus que la latence moyenne " +
                    "en jeu compétitif. Souvent liée au Wi-Fi ou à la saturation montante.",
                    FindingStatus.Probable, FindingCategory.Stability, src));

            // Spec fiche 03: say when a measurement is too variable to conclude.
            var stats = MeasurementStats.From(p.RttsMs);
            if (!stats.IsStable())
                findings.Add(new AuditFinding($"NET.UNSTABLE.{p.Host}",
                    $"Mesure vers {p.Host} trop variable pour conclure",
                    $"Les temps de réponse varient fortement (±{stats.StdDev:F0} ms autour de {stats.Mean:F0} ms). " +
                    "Relancez la mesure au calme avant d'en tirer une conclusion.",
                    FindingStatus.ToVerify, FindingCategory.Informational, src));
        }

        foreach (var r in d.DnsChecks)
        {
            if (!r.Resolved)
                findings.Add(new AuditFinding($"NET.DNS.FAIL.{r.Host}",
                    $"Résolution DNS échouée : {r.Host}",
                    "Un DNS défaillant provoque des lenteurs de chargement. Essayez un autre résolveur.",
                    FindingStatus.Confirmed, FindingCategory.Stability, new[] { $"DNS {r.Host}" }));
            else if (r.ElapsedMs >= SlowDnsMs)
                findings.Add(new AuditFinding($"NET.DNS.SLOW.{r.Host}",
                    $"Résolution DNS lente : {r.Host} ({r.ElapsedMs:F0} ms)",
                    "Une résolution lente retarde l'ouverture des connexions. Un résolveur plus rapide peut aider.",
                    FindingStatus.Probable, FindingCategory.SafeTuning, new[] { $"DNS {r.Host}" }));
        }

        return findings;
    }
}
