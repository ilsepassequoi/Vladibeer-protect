namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Standard de la connexion écran (type + version).</summary>
public enum DisplayLinkStandard
{
    Hdmi14,
    Hdmi20,
    Hdmi21,
    DisplayPort12,
    DisplayPort14,
    DisplayPort20,
    DviDualLink,
    Unknown
}

/// <summary>Verdict : le lien porte-t-il le mode visé ?</summary>
public enum DisplayLinkVerdict
{
    /// <summary>Marge suffisante.</summary>
    Sufficient,
    /// <summary>À la limite du lien.</summary>
    Marginal,
    /// <summary>Le lien ne porte pas ce mode (hors compression).</summary>
    Insufficient,
    /// <summary>Mode ou standard inconnu/invalide.</summary>
    Unknown
}

/// <summary>Bilan de bande passante du lien écran + ses estimations.</summary>
public sealed record DisplayLinkAssessment(
    DisplayLinkVerdict Verdict,
    double RequiredGbps,
    double LinkCapacityGbps,
    bool DscMayHelp,
    string Advice);

/// <summary>
/// Estime PUREMENT si une connexion écran (HDMI / DisplayPort / DVI, par version) peut porter une
/// résolution et une fréquence de rafraîchissement données — le cas très courant d'un écran bridé à 60 Hz
/// par un câble ou un port trop limité (spec fiche 23). Compare un débit vidéo requis estimé à la capacité
/// vidéo publiée du standard.
///
/// <para><b>Honnêteté (fiche 00) :</b> c'est une ESTIMATION — débit requis calculé en 8 bits RGB avec une
/// marge de blanking, capacité = débit vidéo publié du standard ; elle IGNORE la compression DSC, le
/// sous-échantillonnage chroma et les profondeurs de couleur réduites, ce qui est dit explicitement, et
/// signale quand la DSC pourrait tout de même permettre le mode. Elle sert à repérer les incompatibilités
/// nettes (ex. 4K144 sur HDMI 2.0), pas à certifier un mode à la limite près. Aucune promesse de FPS
/// (on parle de Hz portés par le lien) ; l'application ne change ni la résolution ni le câble — conseil
/// guidé. Entrée invalide ou standard inconnu → inconnu.</para>
/// </summary>
public static class DisplayLinkBandwidthAdvisor
{
    /// <summary>Surcoût de blanking appliqué au débit pixels (CVT-R approché).</summary>
    public const double BlankingOverhead = 1.05;
    /// <summary>Bits par pixel considérés (8 bits par canal, RGB).</summary>
    public const int BitsPerPixel = 24;
    /// <summary>En dessous de ce ratio requis/capacité, la marge est jugée suffisante.</summary>
    public const double SufficientMarginFactor = 0.90;

    public static DisplayLinkAssessment Assess(int widthPx, int heightPx, double refreshHz, DisplayLinkStandard link)
    {
        double capacity = CapacityGbps(link);

        bool invalid =
            widthPx <= 0 || heightPx <= 0
            || refreshHz <= 0 || double.IsNaN(refreshHz) || double.IsInfinity(refreshHz)
            || capacity <= 0;

        if (invalid)
        {
            return new DisplayLinkAssessment(DisplayLinkVerdict.Unknown, 0, capacity, false,
                "Mode (résolution/fréquence) ou type de connexion inconnu ou invalide : impossible d'estimer si " +
                "le lien porte ce mode.");
        }

        double required = (double)widthPx * heightPx * refreshHz * BitsPerPixel * BlankingOverhead / 1_000_000_000.0;
        bool dscMayHelp = link is DisplayLinkStandard.Hdmi21 or DisplayLinkStandard.DisplayPort14 or DisplayLinkStandard.DisplayPort20;

        var verdict =
            required <= capacity * SufficientMarginFactor ? DisplayLinkVerdict.Sufficient
            : required <= capacity ? DisplayLinkVerdict.Marginal
            : DisplayLinkVerdict.Insufficient;

        var advice = Advice(verdict, widthPx, heightPx, refreshHz, link, required, capacity, dscMayHelp);
        return new DisplayLinkAssessment(verdict, System.Math.Round(required, 2), System.Math.Round(capacity, 2),
            dscMayHelp, advice);
    }

    private static double CapacityGbps(DisplayLinkStandard link) => link switch
    {
        // Débit VIDÉO publié (après encodage de ligne), en Gbit/s.
        DisplayLinkStandard.Hdmi14 => 8.16,
        DisplayLinkStandard.Hdmi20 => 14.40,
        DisplayLinkStandard.Hdmi21 => 42.60,
        DisplayLinkStandard.DisplayPort12 => 13.82,   // HBR2
        DisplayLinkStandard.DisplayPort14 => 20.74,   // HBR3
        DisplayLinkStandard.DisplayPort20 => 77.37,   // UHBR20
        DisplayLinkStandard.DviDualLink => 7.92,
        _ => 0.0
    };

    private static string Name(DisplayLinkStandard link) => link switch
    {
        DisplayLinkStandard.Hdmi14 => "HDMI 1.4",
        DisplayLinkStandard.Hdmi20 => "HDMI 2.0",
        DisplayLinkStandard.Hdmi21 => "HDMI 2.1",
        DisplayLinkStandard.DisplayPort12 => "DisplayPort 1.2",
        DisplayLinkStandard.DisplayPort14 => "DisplayPort 1.4",
        DisplayLinkStandard.DisplayPort20 => "DisplayPort 2.0",
        DisplayLinkStandard.DviDualLink => "DVI dual-link",
        _ => "connexion inconnue"
    };

    private static string Advice(
        DisplayLinkVerdict verdict, int w, int h, double hz, DisplayLinkStandard link,
        double required, double capacity, bool dscMayHelp)
    {
        string name = Name(link);
        string estimate = $"~{required:0.#} Gbit/s estimés, 8 bits RGB, hors compression";

        return verdict switch
        {
            DisplayLinkVerdict.Sufficient =>
                $"Le lien {name} (~{capacity:0.#} Gbit/s vidéo) porte {w}×{h} à {hz:0} Hz ({estimate}). " +
                "Marge suffisante.",
            DisplayLinkVerdict.Marginal =>
                $"{w}×{h} à {hz:0} Hz ({estimate}) est À LA LIMITE de {name} (~{capacity:0.#} Gbit/s). Cela peut " +
                "passer avec un blanking réduit (CVT-R) ou une profondeur de 8 bits ; si l'écran reste bridé, " +
                (dscMayHelp
                    ? "activer la DSC ou utiliser un câble/port de standard supérieur."
                    : "utiliser un câble/port de standard supérieur."),
            DisplayLinkVerdict.Insufficient =>
                $"{name} (~{capacity:0.#} Gbit/s vidéo) ne porte pas {w}×{h} à {hz:0} Hz ({estimate}). " +
                (dscMayHelp
                    ? "La compression DSC peut toutefois permettre ce mode sur ce standard. "
                    : "Un connecteur/câble de standard supérieur est nécessaire. ") +
                "Vérifier aussi le câble (certifié) et le port effectivement utilisés.",
            _ =>
                "Mode ou type de connexion inconnu ou invalide : impossible d'estimer si le lien porte ce mode."
        };
    }
}
