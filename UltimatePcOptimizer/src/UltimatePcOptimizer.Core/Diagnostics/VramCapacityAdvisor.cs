namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Palier de résolution cible, qui conditionne le besoin en VRAM.</summary>
public enum TargetResolution
{
    /// <summary>1080p (Full HD).</summary>
    P1080,
    /// <summary>1440p (QHD).</summary>
    P1440,
    /// <summary>2160p (4K UHD).</summary>
    P2160,
    /// <summary>Résolution cible inconnue.</summary>
    Unknown
}

/// <summary>Adéquation de la VRAM installée au palier de résolution.</summary>
public enum VramCapacityVerdict { Tight, Adequate, Comfortable, Ample, Unknown }

/// <summary>Bilan de capacité VRAM + conseil guidé.</summary>
public sealed record VramCapacityAssessment(
    VramCapacityVerdict Verdict,
    double TotalVramGib,
    TargetResolution Resolution,
    string Guidance);

/// <summary>
/// Conseille PUREMENT sur la CAPACITÉ de VRAM face au palier de résolution visé (spec fiches 20 / 53–62).
/// Distinct de <see cref="VramHeadroomAdvisor"/> (qui juge le % de VRAM utilisé en temps réel) : ici on
/// situe la quantité installée, car le besoin en VRAM dépend surtout de la RÉSOLUTION et de la qualité des
/// textures — un seuil confortable en 1080p devient juste en 4K.
///
/// <para><b>Honnêteté (fiche 00) :</b> une VRAM insuffisante se traduit par du pop-in de textures et des
/// micro-saccades (saturation), et le levier est de baisser textures/résolution — ce n'est pas un gain de
/// FPS en soi ; purement informatif (l'application ne change pas le matériel) ; VRAM ou résolution
/// inconnue → inconnu, jamais un faux verdict. Seuils documentés par palier. L'usage VRAM temps réel et le
/// total exact viennent de Windows/API constructeur 🔲.</para>
/// </summary>
public static class VramCapacityAdvisor
{
    private const double BytesPerGib = 1024d * 1024d * 1024d;

    /// <summary>Déduit le palier de résolution depuis la largeur active en pixels de l'écran.</summary>
    public static TargetResolution FromWidth(int widthPx) =>
        widthPx <= 0 ? TargetResolution.Unknown
        : widthPx >= 3840 ? TargetResolution.P2160
        : widthPx >= 2560 ? TargetResolution.P1440
        : TargetResolution.P1080;

    public static VramCapacityAssessment Assess(long totalVramBytes, TargetResolution resolution)
    {
        if (totalVramBytes <= 0)
            return new VramCapacityAssessment(VramCapacityVerdict.Unknown, 0, resolution,
                "VRAM indisponible : impossible de situer la mémoire graphique.");
        if (resolution == TargetResolution.Unknown)
            return new VramCapacityAssessment(VramCapacityVerdict.Unknown,
                Math.Round(totalVramBytes / BytesPerGib, 1), resolution,
                "Résolution cible inconnue : impossible de situer le besoin en VRAM (il dépend surtout de la résolution).");

        var gib = Math.Round(totalVramBytes / BytesPerGib, 1);
        var roundedGib = (int)Math.Round(totalVramBytes / BytesPerGib);

        (int tightBelow, int comfortableAt, int ampleAt) = resolution switch
        {
            TargetResolution.P2160 => (8, 12, 16),
            TargetResolution.P1440 => (6, 8, 12),
            _ => (4, 6, 8) // P1080
        };

        VramCapacityVerdict verdict =
            roundedGib < tightBelow ? VramCapacityVerdict.Tight
            : roundedGib < comfortableAt ? VramCapacityVerdict.Adequate
            : roundedGib < ampleAt ? VramCapacityVerdict.Comfortable
            : VramCapacityVerdict.Ample;

        return new VramCapacityAssessment(verdict, gib, resolution,
            Guidance(verdict, gib, Label(resolution), comfortableAt));
    }

    private static string Label(TargetResolution r) => r switch
    {
        TargetResolution.P2160 => "4K",
        TargetResolution.P1440 => "1440p",
        _ => "1080p"
    };

    private static string Guidance(VramCapacityVerdict verdict, double gib, string res, int comfortableAt) =>
        verdict switch
        {
            VramCapacityVerdict.Tight =>
                $"{gib:0.#} Gio de VRAM : juste pour du {res}. Sous {comfortableAt} Gio, la VRAM peut saturer " +
                "(pop-in de textures, micro-saccades) ; le levier est de baisser la qualité des textures ou la " +
                "résolution. Ce n'est pas un gain de FPS en soi.",
            VramCapacityVerdict.Adequate =>
                $"{gib:0.#} Gio : convenable pour du {res}, avec peu de marge pour les textures ultra. Cadré en " +
                "VRAM, pas en FPS.",
            VramCapacityVerdict.Comfortable =>
                $"{gib:0.#} Gio : confortable pour du {res}. Rien à faire côté VRAM.",
            VramCapacityVerdict.Ample =>
                $"{gib:0.#} Gio : large pour du {res}. Au-delà, le gain est marginal sauf textures très lourdes " +
                "ou modding.",
            _ => "VRAM indisponible : impossible de situer la mémoire graphique."
        };
}
