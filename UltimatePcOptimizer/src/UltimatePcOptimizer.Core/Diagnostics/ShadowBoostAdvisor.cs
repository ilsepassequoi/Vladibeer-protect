using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'égaliseur de noirs / rehaussement des ombres (réglage OSD de l'écran).</summary>
public enum ShadowBoostVerdict
{
    /// <summary>Actif en compétition : aide perceptive raisonnable (contraste délavé assumé).</summary>
    ActiveCompetitiveReasonable,
    /// <summary>Inactif en compétition : option à essayer pour la visibilité dans l'ombre.</summary>
    InactiveCompetitiveOptional,
    /// <summary>Actif hors compétition : délave l'image voulue, retour au neutre à envisager.</summary>
    ActiveNonCompetitiveConsiderNeutral,
    /// <summary>Neutre hors compétition : image telle que voulue.</summary>
    NeutralAppropriate
}

/// <summary>Bilan de l'égaliseur de noirs + conseil guidé.</summary>
public sealed record ShadowBoostAdvice(
    ShadowBoostVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur l'ÉGALISEUR DE NOIRS / REHAUSSEMENT DES OMBRES de l'écran (« Black eQualizer »,
/// « Shadow Boost », « Dark Boost »... selon les marques), un réglage OSD qui éclaircit les zones sombres,
/// d'après qu'il est actif et selon le scénario (spec fiche 23 — affichage + règle de vérité fiche 00).
///
/// <para>Position honnête : c'est un VRAI arbitrage de PERCEPTION, pas une performance.
/// <list type="bullet">
/// <item>En compétition, éclaircir les ombres aide à repérer un adversaire tapi dans un coin sombre — un
/// avantage perceptif réel, SANS gain d'images ni résultat garanti. Contrepartie : le contraste est délavé et
/// l'image perd de sa profondeur.</item>
/// <item>Hors compétition, ce rehaussement DÉNATURE l'image voulue par les créateurs → retour au neutre à
/// envisager pour un rendu fidèle.</item>
/// <item>C'est une PRÉFÉRENCE : on l'essaie, on ne l'impose pas.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la VISIBILITÉ perçue contre la
/// fidélité d'image, jamais la cadence. Le changement n'est suggéré que pour revenir au neutre hors
/// compétition. Distinct de <see cref="MonitorOverdriveAdvisor"/> (temps de réponse), de
/// <see cref="BacklightStrobingAdvisor"/> (netteté en mouvement) et de <see cref="ColorRangeAdvisor"/> (plage
/// de couleurs). Réglage dans le menu de l'ÉCRAN (OSD) : l'application ne peut ni le lire ni le modifier →
/// guidé et réversible.</para>
/// </summary>
public static class ShadowBoostAdvisor
{
    private const string Guidance =
        " Réglage dans le menu de l'écran (OSD) : l'application ne peut ni le lire ni le modifier, elle oriente. " +
        "Le sujet est la visibilité perçue contre la fidélité d'image, pas la cadence : aucune promesse de FPS.";

    public static ShadowBoostAdvice Advise(bool shadowBoostActive, UsageScenario scenario)
    {
        bool competitive = scenario == UsageScenario.Competitive;

        if (competitive)
        {
            if (shadowBoostActive)
            {
                return new ShadowBoostAdvice(ShadowBoostVerdict.ActiveCompetitiveReasonable, false, scenario,
                    "Égaliseur de noirs actif en compétition : aide perceptive raisonnable pour repérer un " +
                    "adversaire dans l'ombre. Contrepartie assumée — contraste délavé et image moins profonde ; " +
                    "c'est une préférence, pas un gain d'images." + Guidance);
            }

            return new ShadowBoostAdvice(ShadowBoostVerdict.InactiveCompetitiveOptional, false, scenario,
                "Égaliseur de noirs inactif en compétition : vous pouvez l'ESSAYER pour mieux voir dans les " +
                "zones sombres (avantage perceptif réel, sans résultat garanti). Au prix d'un contraste délavé " +
                "— à vous de juger, rien n'est imposé." + Guidance);
        }

        if (shadowBoostActive)
        {
            return new ShadowBoostAdvice(ShadowBoostVerdict.ActiveNonCompetitiveConsiderNeutral, true, scenario,
                "Égaliseur de noirs actif hors compétition : il dénature l'image voulue (ombres délavées, " +
                "contraste réduit). Pour un rendu fidèle, envisagez un retour au neutre — à garder seulement si " +
                "vous préférez cette visibilité." + Guidance);
        }

        return new ShadowBoostAdvice(ShadowBoostVerdict.NeutralAppropriate, false, scenario,
            "Égaliseur de noirs au neutre hors compétition : l'image est rendue telle que voulue, rien à " +
            "changer." + Guidance);
    }
}
