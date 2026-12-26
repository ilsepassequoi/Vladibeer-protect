using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'entrée brute (« raw input ») de la souris en jeu.</summary>
public enum RawInputVerdict
{
    /// <summary>Le jeu ne propose pas l'entrée brute : la souris passe par Windows.</summary>
    NotAvailableDeferToWindows,
    /// <summary>Entrée brute activée : lecture 1:1, cohérente.</summary>
    EnabledConsistent,
    /// <summary>Disponible mais désactivée, usage compétitif : à activer.</summary>
    DisabledCompetitiveEnable,
    /// <summary>Disponible mais désactivée, usage occasionnel : optionnel.</summary>
    DisabledCasualOptional
}

/// <summary>Bilan de l'entrée brute + conseil guidé.</summary>
public sealed record RawInputAdvice(
    RawInputVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur l'ENTRÉE BRUTE (« raw input ») de la souris EN JEU, d'après sa disponibilité dans le
/// jeu, son activation et le scénario (spec fiche 69 — profils par jeu + règle de vérité fiche 00). L'entrée
/// brute fait lire les mouvements de la souris directement par le jeu, en contournant le traitement du
/// pointeur de Windows.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Avec l'entrée brute, le mouvement est 1:1 et COHÉRENT quel que soit le réglage de pointeur de
/// Windows ; c'est recommandé pour la visée.</item>
/// <item>Quand elle est active, le réglage « Améliorer la précision du pointeur » de Windows n'affecte plus ce
/// jeu — c'est voulu.</item>
/// <item>Si le jeu ne propose pas l'entrée brute, la souris passe par le traitement de Windows : c'est alors
/// le réglage côté Windows qui compte (voir <see cref="PointerPrecisionAdvisor"/>).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la COHÉRENCE de la visée (lecture
/// 1:1), pas la cadence. Le changement n'est suggéré qu'en usage compétitif quand l'entrée brute est disponible
/// mais désactivée. Distinct de <see cref="PointerPrecisionAdvisor"/> (réglage Windows d'accélération),
/// <see cref="PointerSpeedAdvisor"/> (vitesse/paliers) et de <see cref="MouseInputAdvisor"/> (fréquence
/// d'interrogation). Réglage guidé (options de la souris DANS LE JEU) ; l'application ne modifie rien.</para>
/// </summary>
public static class RawInputAdvisor
{
    private const string Guidance =
        " Réglage guidé (options de la souris dans le jeu), réversible ; l'application ne modifie rien. Le sujet " +
        "est la cohérence de la visée (1:1), pas la cadence : aucune promesse de FPS.";

    public static RawInputAdvice Advise(bool rawInputAvailable, bool rawInputEnabled, UsageScenario scenario)
    {
        if (!rawInputAvailable)
        {
            return new RawInputAdvice(RawInputVerdict.NotAvailableDeferToWindows, false, scenario,
                "Ce jeu ne propose pas l'entrée brute : la souris passe par le traitement du pointeur de " +
                "Windows. C'est donc le réglage côté Windows qui compte — vérifiez « Améliorer la précision du " +
                "pointeur » (accélération)." + Guidance);
        }

        if (rawInputEnabled)
        {
            return new RawInputAdvice(RawInputVerdict.EnabledConsistent, false, scenario,
                "Entrée brute activée : le jeu lit la souris directement, mouvement 1:1 et cohérent quel que " +
                "soit le réglage de pointeur de Windows (l'accélération de Windows n'affecte plus ce jeu). Bon " +
                "choix, rien a changer." + Guidance);
        }

        if (scenario is UsageScenario.Competitive or UsageScenario.Mixed)
        {
            return new RawInputAdvice(RawInputVerdict.DisabledCompetitiveEnable, true, scenario,
                "Entrée brute disponible mais désactivée, en usage compétitif : activez-la pour une visée 1:1 " +
                "et cohérente (indépendante des réglages de pointeur de Windows). C'est le choix recommandé pour " +
                "la compétition." + Guidance);
        }

        return new RawInputAdvice(RawInputVerdict.DisabledCasualOptional, false, scenario,
            "Entrée brute disponible mais désactivée, usage occasionnel : l'activer donne un mouvement 1:1 " +
            "indépendant des réglages de Windows, mais hors compétition c'est une préférence." + Guidance);
    }
}
