namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État de santé d'un disque déduit de son statut SMART.</summary>
public enum DriveHealth
{
    /// <summary>Sain d'après le disque.</summary>
    Healthy,
    /// <summary>Avertissement : dégradé, à surveiller.</summary>
    Warning,
    /// <summary>En échec : panne prédite ou en cours.</summary>
    Failing,
    /// <summary>Statut indisponible ou non reconnu.</summary>
    Unknown
}

/// <summary>Bilan SMART + conseil guidé.</summary>
public sealed record SmartStatusAssessment(DriveHealth Health, string Guidance);

/// <summary>
/// Traduit PUREMENT le statut SMART brut d'un disque (chaîne type <c>Win32_DiskDrive.Status</c> :
/// « OK », « Pred Fail », « Degraded », … — spec fiche 46) en un état de santé lisible et un conseil.
/// Le modèle d'inventaire ne porte qu'une CHAÎNE de statut (pas d'attributs SMART détaillés), et
/// « Pred Fail » ne veut rien dire pour l'utilisateur : cette couche normalise les orthographes
/// courantes et dit quoi faire.
///
/// <para><b>Honnêteté (fiche 00) :</b> un échec prédit = « SAUVEGARDER IMMÉDIATEMENT », sans dramatiser
/// un disque sain ; l'application ne touche jamais au disque (constat et conseil seulement) ; un statut
/// vide ou non reconnu devient « inconnu » (lecture non concluante) plutôt qu'un faux « sain ». Aucune
/// promesse de FPS. La lecture réelle du statut reste côté Windows 🔲.</para>
/// </summary>
public static class SmartStatusInterpreter
{
    private static readonly string[] FailingTokens =
        { "pred fail", "predfail", "predict", "fail", "error", "nonrecover", "no contact", "lost comm", "bad", "dead", "dying" };

    private static readonly string[] WarningTokens =
        { "degrad", "stress", "caution", "warn", "service", "starting", "stopping" };

    private static readonly string[] HealthyTokens =
        { "ok", "healthy", "good", "normal", "nominal" };

    public static SmartStatusAssessment Interpret(string? status)
    {
        var normalized = (status ?? string.Empty).Trim().ToLowerInvariant();

        if (normalized.Length == 0 || normalized == "unknown" || normalized == "inconnu")
            return new SmartStatusAssessment(DriveHealth.Unknown, UnknownNote);

        // Booléens de prédiction de panne parfois rapportés tels quels.
        if (normalized == "true") return new SmartStatusAssessment(DriveHealth.Failing, FailingNote);
        if (normalized == "false") return new SmartStatusAssessment(DriveHealth.Healthy, HealthyNote);

        // Priorité au plus grave.
        if (FailingTokens.Any(t => normalized.Contains(t, StringComparison.Ordinal)))
            return new SmartStatusAssessment(DriveHealth.Failing, FailingNote);
        if (WarningTokens.Any(t => normalized.Contains(t, StringComparison.Ordinal)))
            return new SmartStatusAssessment(DriveHealth.Warning, WarningNote);
        if (HealthyTokens.Any(t => normalized.Contains(t, StringComparison.Ordinal)))
            return new SmartStatusAssessment(DriveHealth.Healthy, HealthyNote);

        return new SmartStatusAssessment(DriveHealth.Unknown, UnknownNote);
    }

    private const string HealthyNote =
        "État SMART sain d'après le disque. Rien à signaler ; garder une sauvegarde reste une bonne pratique.";

    private const string WarningNote =
        "État SMART dégradé : le disque signale un avertissement. Sauvegarder par précaution et surveiller ; " +
        "envisager un remplacement si cela persiste. L'application ne touche pas au disque.";

    private const string FailingNote =
        "État SMART en échec : le disque prédit ou subit une panne. SAUVEGARDER IMMÉDIATEMENT vos données et " +
        "prévoir un remplacement. L'application ne touche pas au disque.";

    private const string UnknownNote =
        "État SMART indisponible ou non reconnu : lecture non concluante. Vérifier via l'outil du fabricant du disque.";
}
