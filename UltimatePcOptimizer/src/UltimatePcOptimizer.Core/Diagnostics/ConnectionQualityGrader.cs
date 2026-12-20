using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Overall suitability of a connection for competitive play.</summary>
public enum ConnectionQuality { Excellent, Good, Fair, Poor }

/// <summary>
/// Grades steady-state ping quality — latency, jitter and packet loss together — into one
/// honest verdict for competitive play (spec fiche 84). Complements
/// <see cref="BufferbloatGrader"/> (fiche 85), which grades latency only <i>under load</i>.
/// <para>
/// The overall grade is the <b>worst</b> of the three dimensions: one bad dimension (packet
/// loss above all) sinks the verdict, because in game it does — a low average ping does not
/// save a connection that drops packets. The fair/poor edges reuse
/// <see cref="NetworkAuditService"/>'s finding thresholds, so the headline grade never
/// contradicts the detailed findings. Pure and unit-tested.
/// </para>
/// </summary>
public static class ConnectionQualityGrader
{
    // Finer excellent/good sub-boundaries; the fair/poor edges reuse the finding thresholds.
    public const double ExcellentLatencyMs = 40;
    public const double PoorLatencyMs = 120;        // above HighLatencyMs (80) is Fair; this is the Poor edge
    public const double ExcellentJitterMs = 5;
    public const double GoodJitterMs = 10;
    public const double GoodLossPercent = 1;

    public static ConnectionQuality GradeLatency(double avgMs) =>
        avgMs < ExcellentLatencyMs ? ConnectionQuality.Excellent
        : avgMs < NetworkAuditService.HighLatencyMs ? ConnectionQuality.Good
        : avgMs < PoorLatencyMs ? ConnectionQuality.Fair
        : ConnectionQuality.Poor;

    public static ConnectionQuality GradeJitter(double jitterMs) =>
        jitterMs < ExcellentJitterMs ? ConnectionQuality.Excellent
        : jitterMs < GoodJitterMs ? ConnectionQuality.Good
        : jitterMs < NetworkAuditService.HighJitterMs ? ConnectionQuality.Fair
        : ConnectionQuality.Poor;

    public static ConnectionQuality GradeLoss(double lossPercent) =>
        lossPercent <= 0 ? ConnectionQuality.Excellent
        : lossPercent < GoodLossPercent ? ConnectionQuality.Good
        : lossPercent < NetworkAuditService.PacketLossPercent ? ConnectionQuality.Fair
        : ConnectionQuality.Poor;

    public static ConnectionQualityResult Grade(double avgMs, double jitterMs, double lossPercent)
    {
        var latency = GradeLatency(avgMs);
        var jitter = GradeJitter(jitterMs);
        var loss = GradeLoss(lossPercent);
        var overall = Worst(latency, Worst(jitter, loss));

        // Name the governing factor, in the order that matters most in game: loss, then jitter, then latency.
        string factor = loss == overall ? "pertes de paquets"
            : jitter == overall ? "gigue"
            : "latence";

        string summary = overall switch
        {
            ConnectionQuality.Excellent => "Excellente pour le compétitif : latence basse, gigue faible, aucune perte.",
            ConnectionQuality.Good => $"Bonne pour le compétitif ; marge d'amélioration côté {factor}.",
            ConnectionQuality.Fair => $"Correcte mais perfectible : {factor} à surveiller.",
            _ => $"Médiocre pour le compétitif : {factor} à corriger en priorité.",
        };

        return new ConnectionQualityResult(overall, latency, jitter, loss, summary);
    }

    /// <summary>Grades a measured ping result directly.</summary>
    public static ConnectionQualityResult Grade(PingResult ping) =>
        Grade(ping.AverageMs, ping.JitterMs, ping.LossPercent);

    private static ConnectionQuality Worst(ConnectionQuality a, ConnectionQuality b) =>
        (ConnectionQuality)Math.Max((int)a, (int)b);
}

/// <summary>
/// A connection-quality verdict. <see cref="Overall"/> is the worst of the three per-dimension
/// grades, all exposed so the UI can show the breakdown; <see cref="Summary"/> is a ready-to-show,
/// honest French sentence naming the limiting factor.
/// </summary>
public sealed record ConnectionQualityResult(
    ConnectionQuality Overall,
    ConnectionQuality Latency,
    ConnectionQuality Jitter,
    ConnectionQuality Loss,
    string Summary);
