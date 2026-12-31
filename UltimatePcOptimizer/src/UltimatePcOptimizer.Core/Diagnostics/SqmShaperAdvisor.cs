namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Pure helper that turns measured link speeds into a starting point for SQM (Smart Queue
/// Management) shaper caps on the router (spec fiche 89 — routeur QoS/SQM). Bufferbloat — the
/// latency spike under load that <see cref="BufferbloatGrader"/> grades — is tamed by shaping
/// traffic just below the real line rate so the queue lives in the router's SQM discipline
/// (cake / fq_codel) instead of the modem's bloated buffer. The well-known starting point is
/// ~85–95 % of the measured speed, tuned down if bufferbloat persists.
///
/// <para>This only computes the suggested caps from numbers it is given; measuring the line and
/// configuring the router are outside the app. Honesty (fiche 00): GUIDED only — the app never
/// touches the router, these caps are a documented starting point to set and then tune by
/// re-testing, not a guarantee, and the benefit is latency-under-load, never an FPS figure.</para>
/// </summary>
public static class SqmShaperAdvisor
{
    /// <summary>Default shaper target as a percentage of the measured line rate.</summary>
    public const double DefaultShaperPercent = 90.0;

    /// <summary>Lowest shaper target of the recommended band; below this the link is throttled harder than usually needed.</summary>
    public const double MinShaperPercent = 85.0;

    /// <summary>Highest useful shaper target; at/above 100 % the shaper can't stay ahead of the buffer.</summary>
    public const double MaxShaperPercent = 95.0;

    /// <summary>
    /// Suggests download/upload shaper caps from measured speeds.
    /// </summary>
    /// <param name="downloadMbps">Measured download rate in Mbps. Must be &gt; 0.</param>
    /// <param name="uploadMbps">Measured upload rate in Mbps. Must be &gt; 0.</param>
    /// <param name="percent">Target percentage of the measured rate. Must be in (0, 100]. Defaults to <see cref="DefaultShaperPercent"/>.</param>
    public static SqmShaperAdvice Suggest(double downloadMbps, double uploadMbps, double percent = DefaultShaperPercent)
    {
        if (downloadMbps <= 0 || double.IsNaN(downloadMbps) || double.IsInfinity(downloadMbps))
            throw new ArgumentOutOfRangeException(nameof(downloadMbps), "Le débit descendant mesuré doit être strictement positif.");
        if (uploadMbps <= 0 || double.IsNaN(uploadMbps) || double.IsInfinity(uploadMbps))
            throw new ArgumentOutOfRangeException(nameof(uploadMbps), "Le débit montant mesuré doit être strictement positif.");
        if (percent <= 0 || percent > 100 || double.IsNaN(percent))
            throw new ArgumentOutOfRangeException(nameof(percent), "Le pourcentage de bridage doit être dans (0, 100].");

        double factor = percent / 100.0;
        double down = Math.Round(downloadMbps * factor, 1);
        double up = Math.Round(uploadMbps * factor, 1);

        bool inRecommendedBand = percent >= MinShaperPercent && percent <= MaxShaperPercent;
        string note =
            $"Point de départ SQM : bridez le routeur à ~{percent:0.#}% du débit mesuré " +
            $"(descendant {down} Mbit/s, montant {up} Mbit/s), de préférence avec cake ou fq_codel. " +
            "Re-testez le bufferbloat sous charge et baissez encore si la latence grimpe. " +
            (inRecommendedBand
                ? "Cette valeur est dans la plage conseillée (85–95 %)."
                : "Astuce : 85–95 % est en général le meilleur compromis.") +
            " Conseil guidé : l'application ne configure pas le routeur, et le gain porte sur la " +
            "latence sous charge, pas sur le FPS.";

        return new SqmShaperAdvice(down, up, percent, inRecommendedBand, note);
    }
}

/// <summary>Result of <see cref="SqmShaperAdvisor.Suggest"/>.</summary>
/// <param name="DownloadCapMbps">Suggested download shaper cap (Mbps).</param>
/// <param name="UploadCapMbps">Suggested upload shaper cap (Mbps).</param>
/// <param name="Percent">The percentage of the measured rate used.</param>
/// <param name="InRecommendedBand">True when <see cref="Percent"/> is within the 85–95 % band.</param>
/// <param name="Note">Honest, guided, user-facing explanation.</param>
public sealed record SqmShaperAdvice(
    double DownloadCapMbps,
    double UploadCapMbps,
    double Percent,
    bool InRecommendedBand,
    string Note);
