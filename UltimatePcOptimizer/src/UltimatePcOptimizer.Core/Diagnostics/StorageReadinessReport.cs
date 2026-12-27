namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation du stockage pour le jeu.</summary>
public enum StorageReadinessLevel
{
    /// <summary>Support adéquat et espace suffisant : rien à corriger.</summary>
    Ready,
    /// <summary>Un point gagnerait à être amélioré (support ou marge d'espace).</summary>
    ActionWouldImprove,
    /// <summary>Une action est nécessaire (espace critique).</summary>
    ActionNeeded
}

/// <summary>Bilan composé de préparation du stockage.</summary>
public sealed record StorageReadinessAssessment(
    StorageReadinessLevel Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, deux conseils de stockage déjà produits — le SUPPORT qui héberge les jeux
/// (<see cref="GameDriveMediaAdvisor"/> : NVMe / SSD / HDD) et l'ESPACE LIBRE du disque
/// (<see cref="DiskSpaceAdvisor"/>) — en UN niveau de préparation lisible + UNE étape prioritaire (spec
/// thème stockage + règle de vérité fiche 00).
///
/// <para>Ordre honnête de l'étape :
/// <list type="number">
/// <item>Espace CRITIQUE d'abord — un disque presque plein peut bloquer les mises à jour et l'écriture du
/// cache de shaders, ce qui est plus qu'un inconfort.</item>
/// <item>Support à améliorer ensuite (HDD → SSD) — le gain de confort le plus net sur les chargements et les
/// à-coups de streaming.</item>
/// <item>Espace BAS enfin — marge à regagner, rien de bloquant dans l'immédiat.</item>
/// </list>
/// L'étape mise en avant reprend MOT POUR MOT le conseil dominant déjà vérifié ; le résumé n'énumère que des
/// verdicts et la priorité.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le stockage joue sur les CHARGEMENTS, les
/// à-coups de streaming et l'évitement de blocages, pas sur la cadence soutenue. Quand le support reste
/// « inconnu », le résumé le signale au lieu de prétendre que tout est en ordre. Angle DISTINCT de
/// <see cref="HardwareCapacityReport"/> (capacités CPU/RAM/VRAM) et de <see cref="DirectStorageAdvisor"/>
/// (API de chargement GPU) : ici uniquement le SUBSTRAT de stockage (bon support + marge d'espace). Ce n'est
/// pas un conseiller (hors garde-fou de catalogue) mais il porte son propre test anti-promesse de FPS.
/// L'application ne déplace ni ne supprime rien.</para>
/// </summary>
public static class StorageReadinessReport
{
    public static StorageReadinessAssessment Evaluate(GameDriveAssessment gameDrive, DiskSpaceAdvice diskSpace)
    {
        ArgumentNullException.ThrowIfNull(gameDrive);
        ArgumentNullException.ThrowIfNull(diskSpace);

        bool spaceCritical = diskSpace.Verdict == DiskSpaceVerdict.Critical;
        bool spaceLow = diskSpace.Verdict == DiskSpaceVerdict.Low;
        bool upgradeMedia = gameDrive.Verdict == GameDriveVerdict.UpgradeRecommended;

        StorageReadinessLevel readiness =
            spaceCritical ? StorageReadinessLevel.ActionNeeded
            : (upgradeMedia || spaceLow) ? StorageReadinessLevel.ActionWouldImprove
            : StorageReadinessLevel.Ready;

        string primaryStep =
            spaceCritical ? diskSpace.Advice
            : upgradeMedia ? gameDrive.Guidance
            : spaceLow ? diskSpace.Advice
            : gameDrive.Guidance; // Ready : ancre informative sur l'état du support (y compris « inconnu »)

        return new StorageReadinessAssessment(readiness, primaryStep,
            BuildSummary(gameDrive.Verdict, diskSpace.Verdict, readiness, upgradeMedia, spaceLow));
    }

    private static string BuildSummary(
        GameDriveVerdict media, DiskSpaceVerdict space, StorageReadinessLevel readiness,
        bool upgradeMedia, bool spaceLow)
    {
        string mediaLabel = media switch
        {
            GameDriveVerdict.Ideal => "support ideal",
            GameDriveVerdict.Good => "support correct",
            GameDriveVerdict.UpgradeRecommended => "support a ameliorer",
            _ => "support inconnu"
        };

        string spaceLabel = space switch
        {
            DiskSpaceVerdict.Healthy => "espace sain",
            DiskSpaceVerdict.Low => "espace bas",
            _ => "espace critique"
        };

        string priority = readiness switch
        {
            StorageReadinessLevel.ActionNeeded =>
                "Priorite : liberer de l'espace (peut bloquer mises a jour et cache de shaders).",
            StorageReadinessLevel.ActionWouldImprove when upgradeMedia && spaceLow =>
                "Priorite : support (SSD) \u2192 espace libre.",
            StorageReadinessLevel.ActionWouldImprove when upgradeMedia =>
                "Priorite : support (SSD).",
            StorageReadinessLevel.ActionWouldImprove =>
                "Priorite : regagner de la marge d'espace.",
            _ when media == GameDriveVerdict.Unknown =>
                "Support non identifie : verifiez qu'il s'agit bien d'un SSD.",
            _ =>
                "Rien a corriger cote stockage."
        };

        return $"Stockage : {mediaLabel} \u00b7 {spaceLabel}. {priority}";
    }
}
