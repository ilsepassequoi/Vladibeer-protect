namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// État d'intégrité des fichiers système tel que rapporté par Windows (SFC / DISM). La traduction du
/// texte brut (localisé) de la console vers cet état est faite par la couche Windows ; le Core raisonne
/// sur l'état normalisé, jamais sur du texte fragile.
/// </summary>
public enum ComponentHealthState
{
    /// <summary>Jamais vérifié.</summary>
    NotChecked,
    /// <summary>Aucune corruption signalée.</summary>
    Healthy,
    /// <summary>Corruption détectée mais réparable (DISM /RestoreHealth).</summary>
    Repairable,
    /// <summary>Corruption non réparable par DISM seul.</summary>
    Corrupt,
    /// <summary>Résultat non concluant / indéterminé.</summary>
    Undetermined
}

/// <summary>Action guidée recommandée.</summary>
public enum IntegrityAction
{
    /// <summary>Lancer la vérification initiale (DISM /CheckHealth, lecture rapide).</summary>
    RunInitialCheck,
    /// <summary>Rien à faire.</summary>
    NothingNeeded,
    /// <summary>Réparer avec DISM /RestoreHealth puis SFC.</summary>
    RepairWithDism,
    /// <summary>Réparation plus profonde nécessaire (image/réinstallation).</summary>
    DeeperRepairNeeded,
    /// <summary>Revérifier (relancer ou analyse complète).</summary>
    Recheck
}

/// <summary>Gravité indicative pour le classement/affichage.</summary>
public enum IntegritySeverity { None, Info, Warning, Serious }

/// <summary>Conseil d'intégrité guidé.</summary>
public sealed record IntegrityAdvice(IntegrityAction Action, IntegritySeverity Severity, string Guidance);

/// <summary>
/// Conseiller PUR et GUIDÉ sur l'intégrité des fichiers système (spec fiche 39, « SFC/DISM en lecture »).
/// À partir d'un état d'intégrité normalisé, recommande l'étape SUIVANTE honnête de l'échelle
/// CheckHealth → ScanHealth → RestoreHealth, sans jamais rien lancer : SFC et DISM sont des opérations
/// système élevées (fiche 00/10), l'application ne les exécute pas d'elle-même et ne promet aucune
/// réparation.
///
/// <para>Pendant d'intégrité du <see cref="ComponentStoreAdvisor"/> (qui, lui, concerne le NETTOYAGE du
/// magasin de composants, fiche 30) : ici on parle de CORRUPTION, pas d'espace disque.</para>
/// </summary>
public static class IntegrityCheckAdvisor
{
    public static IntegrityAdvice Advise(ComponentHealthState state) => state switch
    {
        ComponentHealthState.NotChecked => new IntegrityAdvice(
            IntegrityAction.RunInitialCheck, IntegritySeverity.Info,
            "Intégrité non vérifiée. Lancer « DISM /Online /Cleanup-Image /CheckHealth » (lecture rapide " +
            "des drapeaux déjà posés, sans réparation) pour un premier état. Opération en lecture seule."),

        ComponentHealthState.Healthy => new IntegrityAdvice(
            IntegrityAction.NothingNeeded, IntegritySeverity.None,
            "Aucune corruption signalée : rien à faire. CheckHealth ne lit que des drapeaux déjà posés ; " +
            "en cas de doute, « /ScanHealth » analyse réellement le magasin de composants."),

        ComponentHealthState.Repairable => new IntegrityAdvice(
            IntegrityAction.RepairWithDism, IntegritySeverity.Warning,
            "Corruption RÉPARABLE détectée. Étape guidée : « DISM /Online /Cleanup-Image /RestoreHealth » " +
            "(nécessite une source — Windows Update en ligne), puis « sfc /scannow », puis revérifier. " +
            "Opération élevée, non lancée automatiquement."),

        ComponentHealthState.Corrupt => new IntegrityAdvice(
            IntegrityAction.DeeperRepairNeeded, IntegritySeverity.Serious,
            "Corruption signalée comme NON réparable par DISM seul. Sauvegarder vos données d'abord ; une " +
            "réparation sur place depuis une image (ISO) ou une réinstallation peut être nécessaire. " +
            "Rien n'est tenté automatiquement."),

        // Undetermined et toute valeur hors énumération : rester prudent et revérifier.
        _ => new IntegrityAdvice(
            IntegrityAction.Recheck, IntegritySeverity.Info,
            "État d'intégrité indéterminé (résultat non concluant). Relancer « /CheckHealth », ou " +
            "« /ScanHealth » pour une analyse complète."),
    };
}
