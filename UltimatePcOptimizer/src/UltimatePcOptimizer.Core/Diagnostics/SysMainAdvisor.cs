namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict anti-placebo sur le service SysMain (ex-Superfetch).</summary>
public enum SysMainVerdict
{
    /// <summary>SysMain est déjà arrêté : rien à faire (réactivation sans risque, utile surtout sur HDD).</summary>
    Disabled,
    /// <summary>SysMain tourne, aucun problème observé : à laisser (le désactiver est un placebo).</summary>
    RunningLeaveIt,
    /// <summary>SysMain tourne, thrashing soutenu signalé sur SSD : rare, à vérifier avant d'agir.</summary>
    RunningThrashingVerifyFirst,
    /// <summary>SysMain tourne, thrashing soutenu sur disque mécanique : désactivation/manuel raisonnable à tester.</summary>
    RunningThrashingHddReasonable
}

/// <summary>Bilan du service SysMain + conseil guidé.</summary>
public sealed record SysMainAdvice(
    SysMainVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur le service SysMain (anciennement Superfetch) — spec
/// fiche 33 (politique de services) + règle de vérité fiche 00. SysMain précharge en RAM les applications
/// fréquemment utilisées pour accélérer leurs lancements. « Désactiver SysMain pour gagner des FPS » est
/// l'un des réglages placebo les plus répandus.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le laisser actif est le bon défaut. Le désactiver n'apporte AUCUN gain fiable en jeu et peut
/// ralentir le lancement des applications et des jeux.</item>
/// <item>Sur SSD, le bénéfice de SysMain est plus modeste, mais cela ne fait pas de sa désactivation une
/// optimisation : c'est au mieux neutre, au pire une régression de confort.</item>
/// <item>Le SEUL motif légitime d'envisager de le désactiver est un thrashing disque SOUTENU réellement
/// attribué à SysMain — rare sur SSD (souvent un autre processus), plus plausible sur disque mécanique avec
/// peu de RAM, où le passer en manuel/désactivé peut se tester.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; on ne pousse jamais à désactiver « pour la
/// perf ». SysMain est un service : l'écriture réelle du type de démarrage passe par le portail de sûreté
/// de rétrogradation de service (<c>ServiceDemotionGate</c>) et reste côté Windows ; ce conseiller ne fait
/// qu'orienter, de façon guidée et réversible. Entrées booléennes toujours valides : pas d'état « inconnu ».</para>
/// </summary>
public static class SysMainAdvisor
{
    private const string Guidance =
        " SysMain est un service Windows : sa bascule exige l'administrateur et passe par le portail de sûreté " +
        "de rétrogradation de service ; l'application ne la fait pas d'elle-même. Aucune promesse de FPS.";

    public static SysMainAdvice Advise(bool sysMainRunning, bool systemDriveIsSsd, bool sustainedDiskThrashingAttributed)
    {
        if (!sysMainRunning)
        {
            return new SysMainAdvice(SysMainVerdict.Disabled, false,
                "SysMain (ex-Superfetch) est déjà arrêté : rien à faire. Le réactiver est sans risque et peut " +
                "accélérer le lancement des applications — utile surtout sur disque mécanique. Son état ne " +
                "change rien aux FPS." );
        }

        if (!sustainedDiskThrashingAttributed)
        {
            string ssdNote = systemDriveIsSsd
                ? " Sur SSD, son bénéfice est plus modeste, mais le désactiver reste au mieux neutre."
                : " Sur disque mécanique, il aide notablement les temps de chargement.";
            return new SysMainAdvice(SysMainVerdict.RunningLeaveIt, false,
                "SysMain (ex-Superfetch) tourne et aucun problème n'est observé : laissez-le actif. Il précharge " +
                "les applications fréquentes pour accélérer leurs lancements ; le désactiver « pour gagner des " +
                "FPS » est un placebo courant, sans gain fiable en jeu et au prix de lancements plus lents." +
                ssdNote + Guidance);
        }

        if (systemDriveIsSsd)
        {
            return new SysMainAdvice(SysMainVerdict.RunningThrashingVerifyFirst, false,
                "Un thrashing disque soutenu attribué à SysMain est RARE sur SSD : avant toute action, vérifiez " +
                "dans le Moniteur de ressources que c'est bien lui — c'est souvent un autre processus. Si c'est " +
                "confirmé et gênant, une désactivation TEMPORAIRE est un test légitime et réversible, mais ce " +
                "n'est pas une optimisation de jeu." + Guidance);
        }

        return new SysMainAdvice(SysMainVerdict.RunningThrashingHddReasonable, true,
            "Sur disque mécanique avec peu de RAM, un SysMain qui provoque un thrashing disque soutenu est l'un " +
            "des rares cas où le passer en manuel (ou le désactiver) peut être justifié et testé — effet à " +
            "vérifier, réversible. Ce n'est pas un gain de FPS, mais un soulagement du disque dans ce cas précis." +
            Guidance);
    }
}
