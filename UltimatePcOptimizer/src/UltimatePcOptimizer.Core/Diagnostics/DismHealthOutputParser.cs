namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Traduit PUREMENT la sortie console de <c>DISM /Online /Cleanup-Image /CheckHealth</c> (ou
/// <c>/ScanHealth</c>) en un <see cref="ComponentHealthState"/> normalisé, pour alimenter
/// <see cref="IntegrityCheckAdvisor"/> (spec fiche 39). Complète l'incrément précédent : la
/// traduction texte → état, laissée « côté Windows », est en fait de la logique pure et testable.
///
/// <para>Ne reconnaît QUE les phrases canoniques (anglaises) de DISM — « The component store is
/// repairable. » et « No component store corruption detected. ». Tout le reste, une sortie vide, ou un
/// code de sortie non nul (l'opération n'a pas abouti proprement) donne
/// <see cref="ComponentHealthState.Undetermined"/> : <b>honnêteté (fiche 00)</b>, on n'invente pas un
/// verdict « sain » à partir d'une sortie qu'on ne comprend pas (p. ex. une console non anglophone).
/// Ne lance jamais DISM : c'est une étape Windows élevée 🔲 ; ici on ne fait que lire un texte déjà
/// produit.</para>
/// </summary>
public static class DismHealthOutputParser
{
    // Marqueurs en minuscules, recherchés par sous-chaîne (robuste au bruit : en-tête de version,
    // barre de progression, ligne « The operation completed successfully. »).
    private const string RepairableMarker = "component store is repairable";
    private const string HealthyMarker = "no component store corruption detected";

    /// <summary>
    /// Décode <paramref name="output"/>. Un <paramref name="exitCode"/> non nul signale une opération
    /// qui n'a pas abouti : l'état est alors <see cref="ComponentHealthState.Undetermined"/>, quel que
    /// soit le texte.
    /// </summary>
    public static ComponentHealthState Parse(string output, int exitCode = 0)
    {
        ArgumentNullException.ThrowIfNull(output);

        if (exitCode != 0)
            return ComponentHealthState.Undetermined;

        var text = output.ToLowerInvariant();

        // « Réparable » est l'issue actionnable : on la privilégie si elle apparaît.
        if (text.Contains(RepairableMarker, StringComparison.Ordinal))
            return ComponentHealthState.Repairable;

        if (text.Contains(HealthyMarker, StringComparison.Ordinal))
            return ComponentHealthState.Healthy;

        return ComponentHealthState.Undetermined;
    }

    /// <summary>Raccourci : décode la sortie DISM puis renvoie directement le conseil guidé.</summary>
    public static IntegrityAdvice Advise(string output, int exitCode = 0) =>
        IntegrityCheckAdvisor.Advise(Parse(output, exitCode));
}
