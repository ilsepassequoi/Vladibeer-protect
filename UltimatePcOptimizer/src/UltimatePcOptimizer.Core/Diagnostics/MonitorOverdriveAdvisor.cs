namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Artefact de mouvement rapporté par l'utilisateur sur son écran.</summary>
public enum MotionArtifact
{
    /// <summary>Aucun artefact visible.</summary>
    None,
    /// <summary>Traînage classique (ghosting) : rémanence derrière les objets en mouvement.</summary>
    Ghosting,
    /// <summary>Traînage inverse / surbrillance (overshoot, « coronas ») : overdrive excessif.</summary>
    InverseGhosting,
    /// <summary>Non renseigné.</summary>
    Unknown
}

/// <summary>Conseil sur le réglage d'overdrive (temps de réponse) de l'écran.</summary>
public enum OverdriveVerdict
{
    /// <summary>Réglage apparemment bien calibré.</summary>
    WellTuned,
    /// <summary>Monter l'overdrive d'un cran (ghosting).</summary>
    IncreaseRecommended,
    /// <summary>Baisser l'overdrive d'un cran (overshoot).</summary>
    DecreaseRecommended,
    /// <summary>Indéterminé.</summary>
    Unknown
}

/// <summary>Bilan de l'overdrive + conseil guidé.</summary>
public sealed record MonitorOverdriveAdvice(
    OverdriveVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le réglage d'overdrive (aussi appelé « Temps de réponse » ou « OD ») du menu
/// (OSD) de l'écran, à partir de l'artefact de mouvement que l'utilisateur rapporte (spec fiche 23 /
/// écrans). Le ghosting signale un overdrive trop bas, l'overshoot (traînage inverse, surbrillance) un
/// overdrive trop élevé.
///
/// <para><b>Honnêteté (fiche 00) :</b> point anti-placebo central — « le plus fort » n'est PAS le mieux ;
/// l'overdrive maximal crée justement l'overshoot. Le niveau idéal est propre à la dalle et dépend souvent
/// de la fréquence. Cela concerne la NETTETÉ EN MOUVEMENT, pas la performance : aucune promesse de FPS. Le
/// réglage est dans le menu de l'ÉCRAN, pas du PC : l'application ne peut ni le lire ni le modifier — conseil
/// guidé et réversible. Artefact non renseigné → inconnu.</para>
/// </summary>
public static class MonitorOverdriveAdvisor
{
    public static MonitorOverdriveAdvice Advise(MotionArtifact observed)
    {
        switch (observed)
        {
            case MotionArtifact.None:
                return new MonitorOverdriveAdvice(OverdriveVerdict.WellTuned, false,
                    "Aucun artefact de mouvement rapporté : le réglage d'overdrive (« Temps de réponse » / " +
                    "« OD ») de l'écran semble bien calibré. Rien à changer.");

            case MotionArtifact.Ghosting:
                return new MonitorOverdriveAdvice(OverdriveVerdict.IncreaseRecommended, true,
                    "Traînage (ghosting) rapporté : l'overdrive est probablement trop bas. Montez d'un cran le " +
                    "réglage « Overdrive » / « Temps de réponse » / « OD » dans le menu (OSD) de l'écran, puis " +
                    "vérifiez en mouvement. Le niveau idéal dépend de la dalle et souvent de la fréquence. Guidé " +
                    "— réglage de l'écran, pas du PC ; cela concerne la netteté en mouvement, pas les FPS.");

            case MotionArtifact.InverseGhosting:
                return new MonitorOverdriveAdvice(OverdriveVerdict.DecreaseRecommended, true,
                    "Traînage INVERSE / surbrillance (overshoot, « coronas ») rapporté : l'overdrive est trop " +
                    "élevé. Baissez d'un cran le réglage dans le menu de l'écran. « Le plus fort » n'est pas le " +
                    "mieux : c'est l'excès qui crée ces artefacts. Guidé et réversible ; netteté en mouvement, " +
                    "pas les FPS.");

            default:
                return new MonitorOverdriveAdvice(OverdriveVerdict.Unknown, false,
                    "Artefact de mouvement non renseigné : impossible de conseiller un sens de réglage.");
        }
    }
}
