namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le service de télémétrie DiagTrack (choix de confidentialité, pas de perf).</summary>
public enum TelemetryServiceVerdict
{
    /// <summary>Service actif, pas de priorité vie privée exprimée : à laisser (désactiver n'est pas un gain de perf).</summary>
    RunningNoPerfReasonToDisable,
    /// <summary>Service actif, vie privée priorisée : désactivation possible pour la confidentialité seule.</summary>
    RunningDisableForPrivacyOnly,
    /// <summary>Service déjà arrêté/désactivé : télémétrie déjà limitée, rien à faire.</summary>
    AlreadyLimited
}

/// <summary>Bilan du service de télémétrie + conseil guidé.</summary>
public sealed record TelemetryServiceAdvice(
    TelemetryServiceVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le service de télémétrie de Windows — « Expériences des utilisateurs connectés et
/// télémétrie » (DiagTrack) — d'après son état et la priorité donnée par l'utilisateur à la confidentialité
/// (spec fiche 38 — vie privée + règle de vérité fiche 00). Le mythe visé : « désactiver la télémétrie pour
/// gagner des FPS ».
///
/// <para>Position honnête, COMPLÉMENTAIRE de <c>PrivacyRule</c> et <c>AppLaunchTrackingRule</c> (fiche 38),
/// qui agissent sur des bascules HKCU (identifiant de publicité, suivi des lancements) : ici il s'agit du
/// SERVICE de télémétrie, un autre mécanisme.
/// <list type="bullet">
/// <item>Désactiver DiagTrack a un impact de performance négligeable : ce n'est PAS un réglage de FPS, c'est
/// une décision de CONFIDENTIALITÉ.</item>
/// <item>Si la vie privée est une priorité, la désactiver (ou la limiter) est un choix légitime — présenté
/// comme tel, jamais comme un gain de vitesse.</item>
/// <item>Windows peut la réactiver après certaines mises à jour de fonctionnalités : c'est à savoir, et c'est
/// réversible dans les deux sens.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; on ne pousse jamais à désactiver « pour la
/// perf ». Le changement n'est suggéré que lorsque l'utilisateur a lui-même exprimé une priorité de
/// confidentialité. DiagTrack est un service : la bascule réelle passe par le portail de sûreté de
/// rétrogradation de service (<c>ServiceDemotionGate</c>, administrateur, côté Windows) ; ce conseiller ne
/// fait qu'orienter, de façon guidée et réversible. Entrées booléennes toujours valides.</para>
/// </summary>
public static class TelemetryServiceAdvisor
{
    private const string Reversible =
        " Windows peut la réactiver après une mise à jour de fonctionnalités ; c'est réversible dans les deux " +
        "sens.";

    private const string Guidance =
        " Service → la bascule passe par le portail de sûreté de rétrogradation de service " +
        "(`ServiceDemotionGate`, administrateur, côté Windows) ; l'application n'y touche pas, elle oriente. " +
        "Aucune promesse de FPS.";

    public static TelemetryServiceAdvice Advise(bool diagTrackRunning, bool privacyConcernPrioritized)
    {
        if (!diagTrackRunning)
        {
            return new TelemetryServiceAdvice(TelemetryServiceVerdict.AlreadyLimited, false,
                "Le service de télémétrie (DiagTrack) est déjà arrêté/désactivé : la télémétrie est limitée. " +
                "Rien à faire. C'est une posture de confidentialité, pas un gain de performance." + Reversible);
        }

        if (privacyConcernPrioritized)
        {
            return new TelemetryServiceAdvice(TelemetryServiceVerdict.RunningDisableForPrivacyOnly, true,
                "Le service de télémétrie (DiagTrack) est actif. Comme vous priorisez la confidentialité, vous " +
                "pouvez le désactiver ou le limiter — uniquement pour la vie privée, PAS pour les FPS (l'impact " +
                "de performance est négligeable)." + Reversible + Guidance);
        }

        return new TelemetryServiceAdvice(TelemetryServiceVerdict.RunningNoPerfReasonToDisable, false,
            "Le service de télémétrie (DiagTrack) est actif. Le désactiver « pour gagner des FPS » est un " +
            "placebo : son impact de performance est négligeable. C'est une décision de confidentialité, pas " +
            "d'optimisation — laissez-le si la vie privée n'est pas votre priorité ici." + Guidance);
    }
}
