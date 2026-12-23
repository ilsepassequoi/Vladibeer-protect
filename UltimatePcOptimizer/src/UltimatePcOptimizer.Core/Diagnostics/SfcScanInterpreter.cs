namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Issue d'une passe <c>sfc /scannow</c> telle que résumée par la console.</summary>
public enum SfcScanOutcome
{
    /// <summary>Aucune violation d'intégrité trouvée.</summary>
    NoViolations,
    /// <summary>Fichiers corrompus trouvés ET réparés avec succès.</summary>
    RepairedSuccessfully,
    /// <summary>Fichiers corrompus trouvés mais certains n'ont pas pu être réparés.</summary>
    SomeUnrepaired,
    /// <summary>SFC n'a pas pu effectuer l'opération.</summary>
    CouldNotPerform,
    /// <summary>Résumé non reconnu (console non anglophone, format inattendu).</summary>
    Unrecognized
}

/// <summary>Gravité indicative.</summary>
public enum SfcSeverity { None, Info, Warning, Serious }

/// <summary>Évaluation guidée d'une passe SFC.</summary>
public sealed record SfcScanAssessment(SfcScanOutcome Outcome, SfcSeverity Severity, string Guidance);

/// <summary>
/// Traduit PUREMENT le résumé console de <c>sfc /scannow</c> en issue + conseil guidé (spec fiche 39).
/// Pendant SFC du <see cref="DismHealthOutputParser"/> : contrairement à DISM (qui rapporte un ÉTAT du
/// magasin de composants), SFC détecte ET répare en une passe, d'où une énumération d'issue propre.
///
/// <para>Ne reconnaît QUE les phrases canoniques (anglaises) du résumé SFC ; tout le reste (console non
/// anglophone, format inattendu, sortie vide) donne <see cref="SfcScanOutcome.Unrecognized"/> —
/// <b>honnêteté (fiche 00)</b> : on n'invente pas un « tout va bien » à partir d'un texte incompris. Ne
/// lance jamais SFC (opération système élevée 🔲) ni aucune réparation ; se contente de lire et de
/// conseiller l'étape suivante. Les détails par fichier vivent dans CBS.log, non résumé ici.</para>
/// </summary>
public static class SfcScanInterpreter
{
    public static SfcScanAssessment Interpret(string output)
    {
        ArgumentNullException.ThrowIfNull(output);

        var text = output.ToLowerInvariant();

        // L'échec de réparation est l'issue la plus grave : on la teste en premier.
        if (text.Contains("unable to fix", StringComparison.Ordinal))
            return new SfcScanAssessment(SfcScanOutcome.SomeUnrepaired, SfcSeverity.Serious,
                "SFC a trouvé des fichiers corrompus mais n'a pas pu tous les réparer. Étape guidée : " +
                "« DISM /Online /Cleanup-Image /RestoreHealth » (source en ligne), puis relancer " +
                "« sfc /scannow ». Détails par fichier dans CBS.log. Rien n'est tenté automatiquement.");

        if (text.Contains("successfully repaired", StringComparison.Ordinal))
            return new SfcScanAssessment(SfcScanOutcome.RepairedSuccessfully, SfcSeverity.Info,
                "SFC a trouvé des fichiers corrompus et les a réparés. Un redémarrage est conseillé pour " +
                "valider, puis une nouvelle passe « sfc /scannow » ne devrait plus rien signaler. " +
                "Détails dans CBS.log.");

        if (text.Contains("did not find any integrity violations", StringComparison.Ordinal))
            return new SfcScanAssessment(SfcScanOutcome.NoViolations, SfcSeverity.None,
                "SFC n'a trouvé aucune violation d'intégrité : rien à faire.");

        if (text.Contains("could not perform", StringComparison.Ordinal))
            return new SfcScanAssessment(SfcScanOutcome.CouldNotPerform, SfcSeverity.Warning,
                "SFC n'a pas pu effectuer l'opération. Souvent des réparations en attente : redémarrer " +
                "puis relancer, ou passer d'abord par DISM (voire le mode sans échec). Rien n'est tenté " +
                "automatiquement.");

        return new SfcScanAssessment(SfcScanOutcome.Unrecognized, SfcSeverity.Info,
            "Résumé SFC non reconnu (console non anglophone, ou format inattendu). Relancer " +
            "« sfc /scannow » et vérifier le résumé.");
    }
}
