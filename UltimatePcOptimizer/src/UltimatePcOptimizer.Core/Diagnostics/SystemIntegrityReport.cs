namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict combiné d'intégrité système à partir de SFC et/ou DISM.</summary>
public enum SystemIntegrityVerdict
{
    /// <summary>Aucune corruption d'après les vérifications disponibles.</summary>
    Healthy,
    /// <summary>Des réparations ont eu lieu : redémarrer et revérifier.</summary>
    RepairInProgressRecheck,
    /// <summary>Corruption réparable : lancer la réparation guidée.</summary>
    RepairRecommended,
    /// <summary>Corruption non réparable par les outils en ligne : réparation profonde.</summary>
    SeriousCorruption,
    /// <summary>Indéterminé : vérification non concluante ou non effectuée.</summary>
    Undetermined
}

/// <summary>Bilan combiné d'intégrité, avec l'action guidée recommandée.</summary>
public sealed record SystemIntegritySummary(
    SystemIntegrityVerdict Verdict,
    IntegritySeverity Severity,
    IntegrityAction Action,
    string Summary);

/// <summary>
/// Combine PUREMENT les résultats de SFC (<see cref="SfcScanInterpreter"/>) et de DISM
/// (<see cref="DismHealthOutputParser"/>) en un seul verdict d'intégrité et une seule action guidée
/// (spec fiche 39) : les deux outils alimentent la MÊME échelle de réparation, donc l'utilisateur a
/// besoin d'une conclusion unique « voici quoi faire », pas de deux résultats séparés à arbitrer.
///
/// <para>Chaque outil est optionnel (<c>null</c> = non exécuté). Priorité au signal le plus prudent :
/// une corruption non réparable prime, puis une corruption réparable, puis une réparation à confirmer,
/// puis l'indéterminé, et « sain » seulement si un signal positif existe sans rien de pire. <b>Honnêteté
/// (fiche 00) :</b> ne lance ni ne tente aucune réparation ; en l'absence de signal, conclut
/// « indéterminé » plutôt que « sain ». Les lancements réels de SFC/DISM restent côté Windows 🔲.</para>
/// </summary>
public static class SystemIntegrityReport
{
    public static SystemIntegritySummary Combine(ComponentHealthState? dism, SfcScanOutcome? sfc)
    {
        // 1. Corruption non réparable par DISM seul : le plus grave.
        if (dism == ComponentHealthState.Corrupt)
            return Make(SystemIntegrityVerdict.SeriousCorruption, IntegritySeverity.Serious,
                IntegrityAction.DeeperRepairNeeded,
                "Corruption signalée comme non réparable par les outils en ligne. Sauvegarder vos données ; " +
                "une réparation sur place (ISO) ou une réinstallation peut être nécessaire. Rien n'est tenté automatiquement.");

        // 2. Corruption réparable (DISM réparable OU SFC a laissé des fichiers non réparés).
        if (dism == ComponentHealthState.Repairable || sfc == SfcScanOutcome.SomeUnrepaired)
            return Make(SystemIntegrityVerdict.RepairRecommended, IntegritySeverity.Warning,
                IntegrityAction.RepairWithDism,
                "Corruption réparable détectée. Étape guidée : « DISM /Online /Cleanup-Image /RestoreHealth » " +
                "(source en ligne), puis « sfc /scannow », puis revérifier. Rien n'est tenté automatiquement.");

        // 3. Des réparations ont eu lieu : confirmer.
        if (sfc == SfcScanOutcome.RepairedSuccessfully)
            return Make(SystemIntegrityVerdict.RepairInProgressRecheck, IntegritySeverity.Info,
                IntegrityAction.Recheck,
                "Des fichiers ont été réparés. Redémarrer, puis relancer la vérification pour confirmer qu'il ne reste rien.");

        // 4. Signal non concluant d'un outil.
        if (sfc == SfcScanOutcome.CouldNotPerform || sfc == SfcScanOutcome.Unrecognized ||
            dism == ComponentHealthState.Undetermined)
            return Make(SystemIntegrityVerdict.Undetermined, IntegritySeverity.Info,
                IntegrityAction.Recheck,
                "Intégrité indéterminée (vérification non concluante). Relancer « sfc /scannow » et/ou " +
                "« DISM /Online /Cleanup-Image /CheckHealth ».");

        // 5. Signal positif sans rien de pire.
        if (dism == ComponentHealthState.Healthy || sfc == SfcScanOutcome.NoViolations)
            return Make(SystemIntegrityVerdict.Healthy, IntegritySeverity.None,
                IntegrityAction.NothingNeeded,
                "Intégrité système OK d'après les vérifications disponibles : rien à faire.");

        // 6. Aucun signal exploitable (rien vérifié).
        return Make(SystemIntegrityVerdict.Undetermined, IntegritySeverity.Info,
            IntegrityAction.RunInitialCheck,
            "Intégrité non vérifiée. Lancer « sfc /scannow » et/ou « DISM /Online /Cleanup-Image /CheckHealth ».");
    }

    private static SystemIntegritySummary Make(
        SystemIntegrityVerdict verdict, IntegritySeverity severity, IntegrityAction action, string summary) =>
        new(verdict, severity, action, summary);
}
