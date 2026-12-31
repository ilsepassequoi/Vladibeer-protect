using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Mode de connexion d'une manette.</summary>
public enum ControllerConnection
{
    /// <summary>Filaire (USB).</summary>
    Wired,
    /// <summary>Dongle sans fil propriétaire 2,4 GHz.</summary>
    Dongle24Ghz,
    /// <summary>Bluetooth.</summary>
    Bluetooth
}

/// <summary>Verdict sur la latence de connexion d'une manette.</summary>
public enum ControllerConnectionVerdict
{
    /// <summary>Filaire : latence la plus basse.</summary>
    WiredLowest,
    /// <summary>Dongle 2,4 GHz : quasi filaire.</summary>
    DongleNearWired,
    /// <summary>Bluetooth en compétition : préférer filaire ou dongle.</summary>
    BluetoothCompetitivePreferWiredOrDongle,
    /// <summary>Bluetooth hors compétition : convenable.</summary>
    BluetoothCasualFine
}

/// <summary>Bilan de la connexion manette + conseil guidé.</summary>
public sealed record ControllerConnectionAdvice(
    ControllerConnectionVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le MODE DE CONNEXION d'une manette, du plus bas au plus variable en latence : filaire
/// (USB) &lt; dongle propriétaire 2,4 GHz &lt; Bluetooth, selon le scénario (spec fiche compl. — périphériques
/// d'entrée + règle de vérité fiche 00). Distinct de <see cref="MouseInputAdvisor"/> et
/// <see cref="KeyboardPollingAdvisor"/> (taux de scrutation souris/clavier) : ici c'est le LIEN de la manette.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le filaire offre la latence la plus basse et la plus stable ; le dongle 2,4 GHz en est très proche
/// (excellent partout).</item>
/// <item>Le Bluetooth ajoute un peu de latence et la rend plus variable : parfait pour jouer tranquille, moins
/// idéal en compétition → préférer alors le filaire ou le dongle.</item>
/// <item>C'est un choix de BRANCHEMENT, réversible en un instant ; aucune cadence en jeu n'est en cause.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la latence d'entrée, pas la
/// cadence. Le changement n'est suggéré que pour une manette en Bluetooth en contexte compétitif/mixte.
/// Réglage guidé (mode de branchement de la manette) ; l'application ne modifie rien. Le scénario n'ajuste que
/// la formulation pour le Bluetooth.</para>
/// </summary>
public static class ControllerConnectionAdvisor
{
    private const string Guidance =
        " Choix de branchement guidé (filaire / dongle / Bluetooth), réversible ; l'application ne modifie " +
        "rien. Le sujet est la latence d'entrée, pas la cadence : aucune promesse de FPS.";

    public static ControllerConnectionAdvice Advise(ControllerConnection connection, UsageScenario scenario)
    {
        switch (connection)
        {
            case ControllerConnection.Wired:
                return new ControllerConnectionAdvice(ControllerConnectionVerdict.WiredLowest, false, scenario,
                    "Manette filaire (USB) : c'est la latence la plus basse et la plus stable, idéal partout. " +
                    "Rien à changer." + Guidance);

            case ControllerConnection.Dongle24Ghz:
                return new ControllerConnectionAdvice(ControllerConnectionVerdict.DongleNearWired, false, scenario,
                    "Manette sur dongle 2,4 GHz : latence très proche du filaire, excellent pour le jeu. Rien à " +
                    "changer (le filaire reste le plus stable si vous voulez le strict minimum de latence)." +
                    Guidance);

            default: // Bluetooth
                bool competitive = scenario is UsageScenario.Competitive or UsageScenario.Mixed;
                if (competitive)
                {
                    return new ControllerConnectionAdvice(
                        ControllerConnectionVerdict.BluetoothCompetitivePreferWiredOrDongle, true, scenario,
                        "Manette en Bluetooth en contexte compétitif : le Bluetooth ajoute un peu de latence et " +
                        "la rend plus variable. Préférez le filaire (USB) ou le dongle 2,4 GHz pour une entrée " +
                        "plus réactive et régulière." + Guidance);
                }

                return new ControllerConnectionAdvice(ControllerConnectionVerdict.BluetoothCasualFine, false, scenario,
                    "Manette en Bluetooth : parfait pour jouer tranquille. Si vous cherchez la latence la plus " +
                    "basse, passez au filaire ou au dongle 2,4 GHz — sinon rien à changer." + Guidance);
        }
    }
}
