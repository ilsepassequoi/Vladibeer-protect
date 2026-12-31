namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Verdict on whether a measured upstream link comfortably carries a chosen stream
/// (thème réseau, fiches 87/88 — débit montant pour le streaming).
/// </summary>
public enum UploadHeadroom
{
    /// <summary>The stream uses at most <see cref="UploadHeadroomAdvisor.ComfortableMaxRatio"/> of the link.</summary>
    Comfortable,

    /// <summary>The stream fits but leaves little room for retransmits or other traffic.</summary>
    Tight,

    /// <summary>The stream needs more than <see cref="UploadHeadroomAdvisor.TightMaxRatio"/> of the link (drops likely).</summary>
    Insufficient
}

/// <summary>
/// Pure advisor: given the <b>measured</b> upstream bandwidth and the chosen stream bitrate,
/// it tells the user whether their connection comfortably carries the stream and what video
/// bitrate stays comfortable on that link. It complements <see cref="StreamingBitrateAdvisor"/>
/// (which caps by resolution/FPS and platform limits) by checking the one thing a platform
/// table cannot know: the user's own upload link.
///
/// <para>The measurement itself (a real upload speed test) lives on the Windows side and is
/// marked 🔲; this class only reasons about the numbers. GUIDED only — it never changes any
/// network setting. The wording is honest: upload is shared with the rest of the connection,
/// a speed test is a snapshot, and a wired link is steadier than Wi-Fi, so these are
/// guidelines, not guarantees. No unit is invented — Mbps for the link, kbps for the stream,
/// exactly as streaming tools report them.</para>
/// </summary>
public static class UploadHeadroomAdvisor
{
    /// <summary>Default audio bitrate counted alongside the video stream (kbps).</summary>
    public const int DefaultAudioKbps = 160;

    /// <summary>
    /// Overhead multiplier for packetisation and occasional retransmits. A conservative 5 %;
    /// the real figure varies, so this stays a published, modest estimate rather than a promise.
    /// </summary>
    public const double OverheadFactor = 1.05;

    /// <summary>At or below this fraction of the link, the stream is <see cref="UploadHeadroom.Comfortable"/>.</summary>
    public const double ComfortableMaxRatio = 0.50;

    /// <summary>Above <see cref="ComfortableMaxRatio"/> and at or below this, the stream is <see cref="UploadHeadroom.Tight"/>; above it, <see cref="UploadHeadroom.Insufficient"/>.</summary>
    public const double TightMaxRatio = 0.80;

    /// <summary>
    /// Assesses <paramref name="bitrateKbps"/> of video (plus <paramref name="audioKbps"/> of audio)
    /// against a measured <paramref name="uploadMbps"/> upstream link.
    /// </summary>
    /// <param name="uploadMbps">Measured upstream bandwidth in Mbps. Must be &gt; 0 — a failed or
    /// absent measurement is the caller's responsibility to treat as "unknown" and not advise on.</param>
    /// <param name="bitrateKbps">Chosen video bitrate in kbps. Must be &gt;= 0.</param>
    /// <param name="audioKbps">Audio bitrate in kbps counted alongside the video. Defaults to
    /// <see cref="DefaultAudioKbps"/>. Must be &gt;= 0.</param>
    public static UploadHeadroomAdvice Advise(double uploadMbps, int bitrateKbps, int audioKbps = DefaultAudioKbps)
    {
        if (uploadMbps <= 0 || double.IsNaN(uploadMbps) || double.IsInfinity(uploadMbps))
            throw new ArgumentOutOfRangeException(nameof(uploadMbps), "Le débit montant mesuré doit être strictement positif.");
        if (bitrateKbps < 0)
            throw new ArgumentOutOfRangeException(nameof(bitrateKbps), "Le débit vidéo ne peut pas être négatif.");
        if (audioKbps < 0)
            throw new ArgumentOutOfRangeException(nameof(audioKbps), "Le débit audio ne peut pas être négatif.");

        double requiredMbps = (bitrateKbps + audioKbps) * OverheadFactor / 1000.0;
        double usageRatio = requiredMbps / uploadMbps;

        UploadHeadroom verdict =
            usageRatio > TightMaxRatio ? UploadHeadroom.Insufficient
            : usageRatio > ComfortableMaxRatio ? UploadHeadroom.Tight
            : UploadHeadroom.Comfortable;

        // Video bitrate that stays at or under the comfortable ceiling for this link. Floored
        // (not rounded) so the recommended value never itself exceeds the comfortable target.
        double comfortableTotalKbps = uploadMbps * 1000.0 * ComfortableMaxRatio / OverheadFactor;
        int recommendedMaxVideoKbps = (int)Math.Max(0, Math.Floor(comfortableTotalKbps - audioKbps));

        string note = verdict switch
        {
            UploadHeadroom.Comfortable =>
                "Le flux tient confortablement sur le débit montant mesuré. Gardez à l'esprit que " +
                "ce débit est partagé avec le reste de la connexion et qu'un test de débit n'est " +
                "qu'un instantané.",
            UploadHeadroom.Tight =>
                $"Le flux tient mais laisse peu de marge pour les retransmissions ou le trafic " +
                $"simultané. Pour rester confortable (~{ComfortableMaxRatio * 100:0}% du montant), " +
                $"visez au plus {recommendedMaxVideoKbps} kbps vidéo, ou libérez la connexion pendant le direct.",
            _ =>
                $"Le flux dépasse ce que le débit montant mesuré peut soutenir : coupures et images " +
                $"perdues probables. Visez au plus {recommendedMaxVideoKbps} kbps vidéo, ou augmentez " +
                $"le débit montant (de préférence en filaire plutôt qu'en Wi-Fi)."
        };

        return new UploadHeadroomAdvice(
            verdict,
            RequiredMbps: requiredMbps,
            UploadMbps: uploadMbps,
            UsageRatio: usageRatio,
            RecommendedMaxBitrateKbps: recommendedMaxVideoKbps,
            Note: note);
    }
}

/// <summary>Result of <see cref="UploadHeadroomAdvisor.Advise"/>.</summary>
/// <param name="Verdict">Comfortable / Tight / Insufficient.</param>
/// <param name="RequiredMbps">Estimated outbound need (video + audio + overhead), in Mbps.</param>
/// <param name="UploadMbps">The measured upstream link the verdict is based on, in Mbps.</param>
/// <param name="UsageRatio">RequiredMbps ÷ UploadMbps.</param>
/// <param name="RecommendedMaxBitrateKbps">Video bitrate that stays at the comfortable ceiling for this link.</param>
/// <param name="Note">Honest, user-facing explanation.</param>
public sealed record UploadHeadroomAdvice(
    UploadHeadroom Verdict,
    double RequiredMbps,
    double UploadMbps,
    double UsageRatio,
    int RecommendedMaxBitrateKbps,
    string Note);
