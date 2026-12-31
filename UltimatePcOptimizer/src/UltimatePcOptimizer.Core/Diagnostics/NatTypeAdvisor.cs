namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Type de NAT du routeur pour le jeu en ligne.</summary>
public enum NatType
{
    /// <summary>NAT ouvert (Type 1/2 « Ouvert ») : meilleure joignabilité.</summary>
    Open,
    /// <summary>NAT modéré : généralement correct, parfois des limites de session.</summary>
    Moderate,
    /// <summary>NAT strict : joindre/héberger et le matchmaking peuvent poser problème.</summary>
    Strict,
    /// <summary>Type inconnu : à vérifier d'abord (test réseau du jeu/console).</summary>
    Unknown
}

/// <summary>Verdict sur le type de NAT.</summary>
public enum NatTypeVerdict
{
    /// <summary>NAT ouvert sans problème : rien à faire.</summary>
    OpenNothingToDo,
    /// <summary>NAT ouvert mais problèmes : la cause n'est pas le NAT, chercher ailleurs.</summary>
    OpenIssuesLookElsewhere,
    /// <summary>NAT modéré sans problème : généralement correct, n'agir qu'en cas de souci.</summary>
    ModerateUsuallyFine,
    /// <summary>NAT modéré avec problèmes : ouvrir via UPnP / redirection de ports.</summary>
    ModerateOpenUpIfIssues,
    /// <summary>NAT strict : ouvrir (UPnP / ports / IP fixe), vérifier double-NAT / CGNAT.</summary>
    StrictFix,
    /// <summary>Type inconnu : le vérifier d'abord.</summary>
    UnknownCheck
}

/// <summary>Bilan du type de NAT + conseil guidé.</summary>
public sealed record NatTypeAdvice(
    NatTypeVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le TYPE DE NAT du routeur (Ouvert / Modéré / Strict), qui décrit comment le routeur
/// gère les connexions entrantes pour le jeu en ligne / P2P, d'après le type détecté et la présence de
/// problèmes de connectivité (jointure, hébergement, matchmaking, groupe/voix) — spec fiche 82/83 — réseau +
/// règle de vérité fiche 00.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Un NAT strict/modéré peut gêner la JOIGNABILITÉ : mal rejoindre ou héberger, matchmaking appauvri,
/// soucis de groupe/voix, connexions relayées (plus lentes).</item>
/// <item>Le type de NAT n'affecte PAS les FPS et, en général, pas non plus le ping brut vers un serveur
/// dédié : il s'agit de CONNECTIVITÉ et de compatibilité entre pairs.</item>
/// <item>Le correctif est côté ROUTEUR : activer l'UPnP (facile, compromis de sécurité) ou rediriger les
/// ports du jeu avec une IP locale fixe. Un double-NAT (box FAI + routeur perso) cause souvent un NAT strict
/// (passer la box en bridge) ; un CGNAT (NAT opérateur) ne se règle pas sans le FAI.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS. C'est le domaine du ROUTEUR : l'application ne
/// peut rien y changer, elle guide seulement. On ne « corrige » pas un NAT ouvert. Distinct des conseils de
/// latence/priorisation comme <see cref="QosDscpAdvisor"/> — ici la joignabilité, pas la latence.</para>
/// </summary>
public static class NatTypeAdvisor
{
    private const string Guidance =
        " Réglage côté ROUTEUR (UPnP / redirection de ports / bridge de la box) ; l'application ne peut rien y " +
        "changer et guide seulement. Il s'agit de connectivité, pas de cadence : aucune promesse de FPS.";

    public static NatTypeAdvice Advise(NatType natType, bool connectivityIssuesObserved)
    {
        switch (natType)
        {
            case NatType.Strict:
                return new NatTypeAdvice(NatTypeVerdict.StrictFix, true,
                    "NAT strict : jointure/hébergement et matchmaking risquent de poser problème. Activez " +
                    "l'UPnP ou redirigez les ports du jeu avec une IP locale fixe ; vérifiez un éventuel " +
                    "double-NAT (passer la box FAI en bridge) ou un CGNAT (à voir avec le FAI)." + Guidance);

            case NatType.Moderate when connectivityIssuesObserved:
                return new NatTypeAdvice(NatTypeVerdict.ModerateOpenUpIfIssues, true,
                    "NAT modéré avec des soucis de connexion : activer l'UPnP ou rediriger les ports du jeu " +
                    "peut vous rapprocher d'un NAT ouvert et améliorer la jointure/le matchmaking." + Guidance);

            case NatType.Moderate:
                return new NatTypeAdvice(NatTypeVerdict.ModerateUsuallyFine, false,
                    "NAT modéré sans problème constaté : c'est généralement correct. N'agissez (UPnP / " +
                    "redirection de ports) que si vous rencontrez des soucis de jointure ou de groupe." +
                    Guidance);

            case NatType.Open when connectivityIssuesObserved:
                return new NatTypeAdvice(NatTypeVerdict.OpenIssuesLookElsewhere, false,
                    "NAT ouvert mais vous avez des soucis de connexion : le NAT n'est donc pas en cause. " +
                    "Cherchez ailleurs — pare-feu, serveurs du jeu, qualité/latence de la ligne, ou le FAI." +
                    Guidance);

            case NatType.Open:
                return new NatTypeAdvice(NatTypeVerdict.OpenNothingToDo, false,
                    "NAT ouvert : c'est le meilleur cas, rien à faire. N'essayez pas de l'« optimiser » " +
                    "davantage." + Guidance);

            default:
                return new NatTypeAdvice(NatTypeVerdict.UnknownCheck, false,
                    "Type de NAT inconnu : vérifiez-le d'abord via le test réseau du jeu ou de la console " +
                    "avant toute action." + Guidance);
        }
    }
}
