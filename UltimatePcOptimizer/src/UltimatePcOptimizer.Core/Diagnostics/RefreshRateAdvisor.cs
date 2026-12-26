using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Adéquation de la fréquence d'écran MAXIMALE au scénario d'usage.</summary>
public enum RefreshAdequacy
{
    /// <summary>Basse pour l'usage visé.</summary>
    Low,
    /// <summary>Convenable.</summary>
    Adequate,
    /// <summary>Bonne pour le jeu rapide.</summary>
    Good,
    /// <summary>Très élevée, rendements décroissants.</summary>
    Ample,
    /// <summary>Fréquence indisponible.</summary>
    Unknown
}

/// <summary>Bilan d'adéquation de la fréquence d'écran + conseil guidé.</summary>
public sealed record RefreshRateAssessment(
    RefreshAdequacy Adequacy,
    int RefreshHz,
    string Guidance);

/// <summary>
/// Conseille PUREMENT sur la fréquence d'écran MAXIMALE de la dalle face au scénario (spec fiches 23 / 67).
/// Distinct de <c>DisplayRefreshRule</c> (qui détecte un écran bloqué SOUS sa propre fréquence annoncée,
/// un réglage Windows à corriger) et de <c>FpsCapAdvisorRule</c> (qui conseille une limite de FPS) : ici on
/// situe la dalle elle-même — un 60 Hz bride-t-il le jeu compétitif ?
///
/// <para><b>Honnêteté (fiche 00) :</b> une fréquence plus élevée affiche DAVANTAGE des images que le GPU
/// produit déjà et réduit la latence perçue, mais seulement si le GPU suit ; ce n'est pas un gain de FPS en
/// soi. La fréquence maximale est une caractéristique MATÉRIELLE de l'écran — l'application ne la change pas
/// (purement informatif) ; une fréquence ≤ 0 reste « inconnue ». En compétition, le mixte est rangé avec le
/// compétitif (jeu rapide). Seuils documentés.</para>
/// </summary>
public static class RefreshRateAdvisor
{
    public static RefreshRateAssessment Assess(int maxRefreshHz, UsageScenario scenario)
    {
        if (maxRefreshHz <= 0)
            return new RefreshRateAssessment(RefreshAdequacy.Unknown, maxRefreshHz,
                "Fréquence d'écran indisponible : impossible de situer la dalle.");

        var fastPaced = scenario is UsageScenario.Competitive or UsageScenario.Mixed;
        (int lowBelow, int goodAt, int ampleAt) = fastPaced ? (90, 144, 240) : (50, 90, 144);

        RefreshAdequacy adequacy =
            maxRefreshHz < lowBelow ? RefreshAdequacy.Low
            : maxRefreshHz < goodAt ? RefreshAdequacy.Adequate
            : maxRefreshHz < ampleAt ? RefreshAdequacy.Good
            : RefreshAdequacy.Ample;

        return new RefreshRateAssessment(adequacy, maxRefreshHz, Guidance(adequacy, maxRefreshHz, fastPaced));
    }

    private static string Guidance(RefreshAdequacy adequacy, int hz, bool fastPaced) => adequacy switch
    {
        RefreshAdequacy.Low => fastPaced
            ? $"{hz} Hz : bas pour le jeu rapide. Une dalle à fréquence plus élevée (144 Hz et plus) affiche " +
              "davantage des images que le GPU produit déjà et réduit la latence perçue — mais c'est une " +
              "caractéristique matérielle de l'écran, pas un réglage, et ce n'est pas un gain de FPS en soi."
            : $"{hz} Hz : bas même pour un usage général (60 Hz est la base courante). La fréquence est une " +
              "caractéristique matérielle de l'écran ; l'application ne la change pas.",
        RefreshAdequacy.Adequate => fastPaced
            ? $"{hz} Hz : convenable. Un cran au-dessus (144 Hz et plus) se ressent en compétition, mais {hz} Hz " +
              "reste jouable. Caractéristique matérielle de l'écran, pas un gain de FPS."
            : $"{hz} Hz : convenable pour un usage général et le streaming. Rien d'indispensable à changer.",
        RefreshAdequacy.Good =>
            $"{hz} Hz : bon pour le jeu rapide. Au-delà (240 Hz et plus), les gains de fluidité perçue décroissent.",
        RefreshAdequacy.Ample =>
            $"{hz} Hz : très élevé. Rendements décroissants au-delà ; l'important est que le GPU suive ce rythme.",
        _ => "Fréquence d'écran indisponible : impossible de situer la dalle."
    };
}
