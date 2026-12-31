namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'optimisation planifiée des lecteurs (TRIM sur SSD, défragmentation sur HDD).</summary>
public enum StorageOptimizeVerdict
{
    /// <summary>SSD + optimisation planifiée active : TRIM périodique assuré, rien à faire.</summary>
    SsdScheduledTrimFine,
    /// <summary>SSD + optimisation planifiée désactivée : réactiver pour le TRIM périodique.</summary>
    SsdEnableScheduledTrim,
    /// <summary>Disque mécanique + optimisation planifiée active : défragmentation utile, à laisser.</summary>
    HddScheduledDefragFine,
    /// <summary>Disque mécanique + optimisation planifiée désactivée : réactiver la défragmentation.</summary>
    HddEnableScheduledDefrag
}

/// <summary>Bilan de l'optimisation planifiée du lecteur + conseil guidé.</summary>
public sealed record StorageOptimizeAdvice(
    StorageOptimizeVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur l'optimisation planifiée des lecteurs de Windows — la tâche « Optimiser les
/// lecteurs » (dfrgui / tâche planifiée) — d'après le type de disque et l'état de cette planification (spec
/// fiche 47 — stockage/SSD + règle de vérité fiche 00). Windows adapte seul l'opération au support : il
/// envoie le TRIM (retrim) périodique sur un SSD et défragmente un disque mécanique. Le mythe visé :
/// « défragmenter son SSD pour gagner en performances ».
///
/// <para>Position honnête, DISTINCTE de <c>TrimStatusRule</c> (fiche 47), qui vérifie l'indicateur NTFS
/// global d'activation du TRIM (<c>DisableDeleteNotify</c>) : ici on parle de la PLANIFICATION de la tâche
/// d'optimisation, pas de l'indicateur global.
/// <list type="bullet">
/// <item>Sur SSD, il ne faut JAMAIS défragmenter manuellement : c'est inutile et cela ajoute de l'usure
/// d'écriture pour rien. La tâche planifiée se contente d'un TRIM, ce qui est bénéfique.</item>
/// <item>Sur disque mécanique, la défragmentation planifiée reste utile pour limiter la fragmentation ; mieux
/// vaut laisser la tâche active.</item>
/// <item>Quand la planification est désactivée, la réactiver est le bon réflexe (TRIM sur SSD,
/// défragmentation sur HDD), de façon réversible.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de la bonne tenue du stockage dans
/// le temps, pas d'images par seconde. La tâche « Optimiser les lecteurs » est intégrée à Windows et
/// réversible ; l'application ne la modifie pas, elle oriente. Entrées booléennes toujours valides : pas
/// d'état « inconnu ».</para>
/// </summary>
public static class StorageOptimizeAdvisor
{
    private const string NeverDefragSsd =
        " Ne défragmentez jamais manuellement un SSD : inutile et usure superflue.";

    private const string Guidance =
        " Tâche « Optimiser les lecteurs » intégrée à Windows (dfrgui), réversible ; l'application ne la " +
        "modifie pas, elle oriente. Aucune promesse de FPS.";

    public static StorageOptimizeAdvice Advise(bool driveIsSsd, bool scheduledOptimizationEnabled)
    {
        if (driveIsSsd)
        {
            if (scheduledOptimizationEnabled)
            {
                return new StorageOptimizeAdvice(StorageOptimizeVerdict.SsdScheduledTrimFine, false,
                    "Lecteur SSD : l'optimisation planifiée est active et se limite au TRIM (retrim) périodique, " +
                    "ce qui garde le SSD performant dans le temps. Rien à faire." + NeverDefragSsd + Guidance);
            }

            return new StorageOptimizeAdvice(StorageOptimizeVerdict.SsdEnableScheduledTrim, true,
                "Lecteur SSD : l'optimisation planifiée est désactivée. Réactivez-la pour que Windows exécute le " +
                "TRIM périodique (il ne défragmente pas un SSD), ce qui maintient ses performances." +
                NeverDefragSsd + Guidance);
        }

        if (scheduledOptimizationEnabled)
        {
            return new StorageOptimizeAdvice(StorageOptimizeVerdict.HddScheduledDefragFine, false,
                "Disque mécanique : l'optimisation planifiée défragmente le disque, ce qui est utile pour " +
                "limiter la fragmentation et garder des accès réguliers. Laissez la tâche active." + Guidance);
        }

        return new StorageOptimizeAdvice(StorageOptimizeVerdict.HddEnableScheduledDefrag, true,
            "Disque mécanique : l'optimisation planifiée est désactivée. Réactivez la défragmentation planifiée " +
            "pour limiter la fragmentation dans le temps ; c'est réversible." + Guidance);
    }
}
