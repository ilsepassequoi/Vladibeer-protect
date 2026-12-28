namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la mise à l'échelle côté réception (RSS) de la carte réseau.</summary>
public enum ReceiveSideScalingVerdict
{
    /// <summary>La carte/le pilote n'expose pas le RSS : rien à faire.</summary>
    NotSupportedNothingToDo,
    /// <summary>RSS activé : état normal sur un système multicœur, à laisser.</summary>
    EnabledLeaveOn,
    /// <summary>RSS désactivé : à réactiver (souvent coupé à tort par un « tweak »).</summary>
    DisabledReenable
}

/// <summary>Bilan de la mise à l'échelle côté réception (RSS) + conseil guidé.</summary>
public sealed record ReceiveSideScalingAdvice(
    ReceiveSideScalingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la MISE À L'ÉCHELLE CÔTÉ RÉCEPTION (Receive Side Scaling, RSS) — propriété avancée
/// de la carte réseau qui répartit le traitement des paquets entrants sur plusieurs cœurs CPU au lieu d'un
/// seul — selon qu'elle soit exposée par le pilote et activée (spec fiches 82/83 — réseau + règle de vérité
/// fiche 00).
///
/// <para>Position honnête (anti-placebo) : sur un système multicœur moderne, le RSS est normalement ACTIVÉ
/// par défaut et doit le rester — il évite qu'un seul cœur plafonne sous charge réseau. Certains vieux
/// « guides d'optimisation » conseillent à tort de le désactiver, ce qui est contre-productif. Son effet est
/// surtout sensible à fort débit (téléchargements, streaming) ; pour le trafic léger d'un jeu en ligne il est
/// minime, mais il n'y a aucune raison de le couper.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le RSS concerne le traitement des paquets,
/// pas la cadence de rendu. Propriété avancée de la carte réseau (Gestionnaire de périphériques), guidée ;
/// l'application ne modifie rien. À mettre en regard des autres réglages de carte réseau
/// (<see cref="NetworkAdapterTuningAdvisor"/>) et de <see cref="NetworkThrottlingIndexAdvisor"/>.</para>
/// </summary>
public static class ReceiveSideScalingAdvisor
{
    private const string Guidance =
        " Propriété avancée de la carte réseau (Gestionnaire de périphériques), guidée ; l'application ne " +
        "modifie rien. Le RSS concerne le traitement des paquets, pas la cadence : aucune promesse de FPS.";

    public static ReceiveSideScalingAdvice Advise(bool rssSupported, bool rssEnabled)
    {
        if (!rssSupported)
        {
            return new ReceiveSideScalingAdvice(ReceiveSideScalingVerdict.NotSupportedNothingToDo, false,
                "La carte réseau ou son pilote n'expose pas la mise à l'échelle côté réception (RSS) : rien à " +
                "faire ici." + Guidance);
        }

        if (rssEnabled)
        {
            return new ReceiveSideScalingAdvice(ReceiveSideScalingVerdict.EnabledLeaveOn, false,
                "Mise à l'échelle côté réception (RSS) activée : c'est l'état normal sur un système " +
                "multicœur, le traitement des paquets entrants se répartit sur plusieurs cœurs. Laissez-la " +
                "activée." + Guidance);
        }

        return new ReceiveSideScalingAdvice(ReceiveSideScalingVerdict.DisabledReenable, true,
            "Mise à l'échelle côté réception (RSS) désactivée : c'est souvent le fait d'un « tweak » mal " +
            "avisé. Réactivez-la pour que le traitement des paquets entrants se répartisse sur plusieurs " +
            "cœurs et qu'un seul cœur ne plafonne pas sous charge. L'effet est minime sur le trafic léger " +
            "d'un jeu, mais il n'y a aucune raison de la laisser coupée." + Guidance);
    }
}
