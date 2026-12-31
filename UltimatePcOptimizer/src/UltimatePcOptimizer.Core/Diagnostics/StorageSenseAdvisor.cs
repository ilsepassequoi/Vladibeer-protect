namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Cadence d'exécution de l'Assistant Stockage (Storage Sense).</summary>
public enum StorageSenseCadence
{
    /// <summary>L'assistant ne s'exécute pas sur une planification.</summary>
    Off,
    /// <summary>Uniquement quand l'espace disque est faible (défaut Windows).</summary>
    WhenLowOnDisk,
    /// <summary>Tous les jours.</summary>
    Daily,
    /// <summary>Toutes les semaines.</summary>
    Weekly,
    /// <summary>Tous les mois.</summary>
    Monthly
}

/// <summary>
/// Configuration de l'Assistant Stockage telle que lue dans Paramètres → Système → Stockage.
/// Les rétentions sont en jours ; 0 = « jamais » (pas de suppression automatique).
/// </summary>
public sealed record StorageSenseConfig(
    bool Enabled,
    StorageSenseCadence Cadence,
    bool TempFilesCleanup,
    int RecycleBinRetentionDays,
    int DownloadsRetentionDays);

/// <summary>Verdict sur la configuration de l'Assistant Stockage.</summary>
public enum StorageSenseVerdict
{
    /// <summary>Assistant désactivé : optionnel, nettoyage manuel possible à la place.</summary>
    Disabled,
    /// <summary>Activé avec la suppression automatique du dossier Téléchargements : RISQUE de perte de données.</summary>
    DownloadsAtRisk,
    /// <summary>Activé avec des réglages sûrs : bonne hygiène de maintenance.</summary>
    HealthyConfiguration
}

/// <summary>Bilan de l'Assistant Stockage + conseil guidé.</summary>
public sealed record StorageSenseAdvice(
    StorageSenseVerdict Verdict,
    bool DownloadsAutoDeleteActive,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la configuration de l'Assistant Stockage (Storage Sense), le nettoyage
/// AUTOMATIQUE et planifié de Windows — distinct du nettoyage manuel sur candidats (`CleanupPlanner`)
/// et de la capacité disque (`DiskSpaceAdvisor`). Spec fiche 30.
///
/// <para>Idée directrice honnête : garder automatiquement une MARGE d'espace libre est une bonne
/// hygiène (un disque saturé peut provoquer des échecs d'écriture et des à-coups, et un SSD comme le
/// fichier d'échange / le cache de shaders respirent mieux avec de la marge), MAIS c'est de la
/// MAINTENANCE, pas un réglage de performance — aucune promesse de FPS.</para>
///
/// <para>Le vrai piège, signalé en priorité : la suppression automatique du dossier
/// <b>Téléchargements</b>. Les joueurs y conservent souvent des installeurs, des mods, des configs et
/// des clips ; laisser l'Assistant Stockage y supprimer les fichiers anciens risque de détruire des
/// fichiers voulus. Recommandation : mettre la rétention des Téléchargements sur « Jamais » (0), tout
/// en gardant le nettoyage des fichiers temporaires et la vidange différée de la corbeille, qui sont
/// sûrs (la corbeille contient déjà du contenu supprimé).</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> lecture seule — l'application ne modifie aucun réglage, elle
/// oriente vers Paramètres → Système → Stockage, de façon guidée et réversible ; aucune promesse de
/// FPS ; l'entrée est toujours valide (pas d'état « inconnu »), une rétention ≤ 0 vaut « jamais ».</para>
/// </summary>
public static class StorageSenseAdvisor
{
    private const string Guidance =
        " Réglage guidé : Paramètres → Système → Stockage → Assistant Stockage. L'application ne modifie " +
        "rien. Aucune promesse de FPS.";

    public static StorageSenseAdvice Advise(StorageSenseConfig config)
    {
        bool downloadsAutoDelete = config.DownloadsRetentionDays > 0;

        if (!config.Enabled)
        {
            return new StorageSenseAdvice(StorageSenseVerdict.Disabled, false,
                "L'Assistant Stockage est désactivé. C'est optionnel : l'activer garde automatiquement une marge " +
                "d'espace libre (utile pour éviter un disque saturé — échecs d'écriture, à-coups — et laisser " +
                "respirer le fichier d'échange et le cache de shaders), mais c'est de l'hygiène de maintenance, " +
                "pas de la performance. Si vous préférez nettoyer à la main, le laisser désactivé convient. Si " +
                "vous l'activez, mettez la rétention du dossier Téléchargements sur « Jamais » pour ne pas perdre " +
                "d'installeurs, de mods ou de clips." + Guidance);
        }

        string cadenceNote = config.Cadence == StorageSenseCadence.Off
            ? " Note : l'assistant est activé mais sa cadence est sur « Off » — il ne s'exécutera pas " +
              "automatiquement tant qu'une cadence (faible espace / quotidienne / hebdo / mensuelle) n'est pas choisie."
            : string.Empty;

        string tempNote = config.TempFilesCleanup
            ? string.Empty
            : " Le nettoyage des fichiers temporaires est désactivé : l'activer est sûr et récupère de l'espace sans risque.";

        if (downloadsAutoDelete)
        {
            return new StorageSenseAdvice(StorageSenseVerdict.DownloadsAtRisk, true,
                "L'Assistant Stockage supprimera automatiquement les fichiers du dossier Téléchargements de plus de " +
                config.DownloadsRetentionDays + " jours. Les joueurs y gardent souvent des installeurs, des mods, des " +
                "configs et des clips : ce réglage risque de détruire des fichiers voulus. Recommandation — mettre la " +
                "rétention des Téléchargements sur « Jamais » (0), tout en conservant le nettoyage des fichiers " +
                "temporaires et la vidange différée de la corbeille, qui sont sûrs. C'est une question de sécurité des " +
                "données, pas de performance." + tempNote + cadenceNote + Guidance);
        }

        return new StorageSenseAdvice(StorageSenseVerdict.HealthyConfiguration, false,
            "Configuration sûre : l'Assistant Stockage ne touche PAS au dossier Téléchargements (rétention « Jamais »), " +
            "il se limite aux fichiers temporaires et à la vidange différée de la corbeille — du contenu déjà supprimé. " +
            "Bonne hygiène de maintenance : une marge d'espace libre évite un disque saturé et ses à-coups, mais ce " +
            "n'est pas un réglage de FPS." + tempNote + cadenceNote + Guidance);
    }
}
