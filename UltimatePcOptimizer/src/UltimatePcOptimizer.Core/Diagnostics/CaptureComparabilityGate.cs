namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Profil léger d'une capture, suffisant pour juger la comparabilité avant/après.</summary>
public sealed record CaptureProfile(string? Application, int FrameCount, int DroppedFrames)
{
    /// <summary>Construit le profil à partir d'une capture PresentMon décodée.</summary>
    public static CaptureProfile From(PresentMonCapture capture)
    {
        ArgumentNullException.ThrowIfNull(capture);
        return new CaptureProfile(capture.Application, capture.FrametimesMs.Count, capture.DroppedFrames);
    }
}

/// <summary>Verdict de comparabilité de deux captures.</summary>
public enum CaptureComparability
{
    /// <summary>Comparables : une comparaison avant/après est légitime.</summary>
    Comparable,
    /// <summary>Comparables, mais avec des réserves à afficher.</summary>
    ComparableWithCaveats,
    /// <summary>Non comparables : conclure serait malhonnête.</summary>
    NotComparable
}

/// <summary>Résultat de <see cref="CaptureComparabilityGate.Evaluate(CaptureProfile, CaptureProfile)"/>.</summary>
public sealed record CaptureComparabilityResult(
    CaptureComparability Verdict,
    IReadOnlyList<string> Blockers,
    IReadOnlyList<string> Caveats,
    string Summary);

/// <summary>
/// Décide PUREMENT si deux captures (avant / après) peuvent servir à une comparaison honnête, AVANT
/// que <see cref="FrametimeComparer"/> ne tire une conclusion (spec fiche 03 « performances mesurables »,
/// fiche 70 « validation en conditions réelles »). <see cref="FrametimeComparer"/> teste déjà la
/// significativité statistique et exige des captures concluantes, mais il ne vérifie pas que l'on compare
/// bien la MÊME application, sur des mesures non contaminées par des images perdues, et de tailles
/// comparables — sans quoi un « gain » ne voudrait rien dire.
///
/// <para><b>Honnêteté (fiche 00) :</b> ce portail ne mesure rien ; il garde-fou la comparaison. En cas de
/// doute sérieux, il bloque. La capture réelle (PresentMon/ETW) reste une étape Windows 🔲.</para>
/// </summary>
public static class CaptureComparabilityGate
{
    /// <summary>Nombre minimal d'images par capture (aligné sur <c>FrametimeStats.IsConclusive</c>).</summary>
    public const int MinFrames = 1000;
    /// <summary>Au-delà de ce taux d'images perdues, la capture est jugée contaminée (blocage).</summary>
    public const double MaxDroppedRatio = 0.05;
    /// <summary>Entre ce taux et le maximum, on compare avec réserve.</summary>
    public const double WarnDroppedRatio = 0.02;
    /// <summary>Déséquilibre de taille (grande/petite) au-delà duquel on émet une réserve.</summary>
    public const int ImbalanceFactor = 10;

    public static CaptureComparabilityResult Evaluate(PresentMonCapture before, PresentMonCapture after)
        => Evaluate(CaptureProfile.From(before), CaptureProfile.From(after));

    public static CaptureComparabilityResult Evaluate(CaptureProfile before, CaptureProfile after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        if (before.FrameCount < 0 || after.FrameCount < 0)
            throw new ArgumentOutOfRangeException(nameof(before), "Nombre d'images négatif.");
        if (before.DroppedFrames < 0 || after.DroppedFrames < 0)
            throw new ArgumentOutOfRangeException(nameof(before), "Nombre d'images perdues négatif.");

        var blockers = new List<string>();
        var caveats = new List<string>();

        // Taille suffisante.
        if (before.FrameCount < MinFrames)
            blockers.Add($"Capture « avant » trop courte ({before.FrameCount} images, minimum {MinFrames}).");
        if (after.FrameCount < MinFrames)
            blockers.Add($"Capture « après » trop courte ({after.FrameCount} images, minimum {MinFrames}).");

        // Images perdues (contamination de la mesure).
        ClassifyDropped("avant", before, blockers, caveats);
        ClassifyDropped("après", after, blockers, caveats);

        // Même application.
        bool beforeKnown = !string.IsNullOrWhiteSpace(before.Application);
        bool afterKnown = !string.IsNullOrWhiteSpace(after.Application);
        if (beforeKnown && afterKnown)
        {
            if (!string.Equals(before.Application!.Trim(), after.Application!.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                blockers.Add($"Applications différentes (« {before.Application} » vs « {after.Application} ») : " +
                             "la comparaison n'aurait pas de sens.");
        }
        else
        {
            caveats.Add("Application non identifiée dans au moins une capture : vérifiez qu'il s'agit bien du même jeu.");
        }

        // Déséquilibre de taille (seulement si les deux dépassent le minimum).
        if (before.FrameCount >= MinFrames && after.FrameCount >= MinFrames)
        {
            int hi = Math.Max(before.FrameCount, after.FrameCount);
            int lo = Math.Min(before.FrameCount, after.FrameCount);
            if (lo > 0 && hi > lo * ImbalanceFactor)
                caveats.Add($"Tailles très déséquilibrées ({before.FrameCount} vs {after.FrameCount} images) : " +
                            "préférez des sessions de durée voisine.");
        }

        CaptureComparability verdict =
            blockers.Count > 0 ? CaptureComparability.NotComparable :
            caveats.Count > 0 ? CaptureComparability.ComparableWithCaveats :
            CaptureComparability.Comparable;

        string summary = verdict switch
        {
            CaptureComparability.NotComparable =>
                "Captures non comparables : conclure à un gain ou un recul serait malhonnête. " +
                "Corrigez les points bloquants puis relancez la mesure.",
            CaptureComparability.ComparableWithCaveats =>
                "Captures comparables, mais avec des réserves à garder à l'esprit.",
            _ =>
                "Captures comparables : une comparaison avant/après peut être menée."
        };

        return new CaptureComparabilityResult(verdict, blockers, caveats, summary);
    }

    private static void ClassifyDropped(string label, CaptureProfile p, List<string> blockers, List<string> caveats)
    {
        long total = (long)p.FrameCount + p.DroppedFrames;
        if (total == 0) return;
        double ratio = (double)p.DroppedFrames / total;
        if (ratio > MaxDroppedRatio)
            blockers.Add($"Trop d'images perdues « {label} » ({ratio * 100:0.0} %, maximum {MaxDroppedRatio * 100:0} %) : mesure contaminée.");
        else if (ratio > WarnDroppedRatio)
            caveats.Add($"Images perdues notables « {label} » ({ratio * 100:0.0} %) : interprétez l'écart avec prudence.");
    }
}
