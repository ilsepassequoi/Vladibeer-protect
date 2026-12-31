using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Mode de connexion d'un clavier.</summary>
public enum KeyboardConnection
{
    /// <summary>Filaire (USB).</summary>
    Wired,
    /// <summary>Dongle sans fil propriétaire 2,4 GHz.</summary>
    Dongle24Ghz,
    /// <summary>Bluetooth.</summary>
    Bluetooth
}

/// <summary>Verdict sur la latence de connexion d'un clavier.</summary>
public enum KeyboardConnectionVerdict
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

/// <summary>Bilan de la connexion clavier + conseil guidé.</summary>
public sealed record KeyboardConnectionAdvice(
    KeyboardConnectionVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le MODE DE CONNEXION d'un clavier, du plus bas au plus variable en latence : filaire
/// (USB) &lt; dongle propriétaire 2,4 GHz &lt; Bluetooth, selon le scénario (spec fiche 67 — périphériques
/// d'entrée + règle de vérité fiche 00). Complète le trio avec <see cref="MouseConnectionAdvisor"/> et
/// <see cref="ControllerConnectionAdvisor"/> ; distinct de <see cref="KeyboardPollingAdvisor"/> (taux de
/// scrutation) et de <see cref="KeyboardActuationAdvisor"/> (point d'actionnement) : ici c'est le LIEN du clavier.
///
/// <para>Position honnête, à jour, propre au clavier :
/// <list type="bullet">
/// <item>Le filaire offre la latence la plus basse et la plus stable ; le dongle 2,4 GHz des claviers de jeu
/// modernes en est très proche (niveau compétitif — on ne dénigre pas le sans-fil 2,4 GHz actuel).</item>
/// <item>Le Bluetooth ajoute de la latence et la rend plus variable ; en plus, beaucoup de claviers Bluetooth
/// se mettent en veille et la PREMIÈRE frappe après une pause peut être retardée ou perdue. Parfait pour la
/// bureautique, moins idéal en compétition → préférer alors le filaire ou le dongle.</item>
/// <item>C'est un choix de BRANCHEMENT, réversible en un instant ; aucune cadence en jeu n'est en cause.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la latence d'entrée, pas la
/// cadence. Le changement n'est suggéré que pour un clavier en Bluetooth en contexte compétitif/mixte. Réglage
/// guidé (mode de branchement du clavier) ; l'application ne modifie rien. Le scénario n'ajuste que la
/// formulation pour le Bluetooth.</para>
/// </summary>
public static class KeyboardConnectionAdvisor
{
    private const string Guidance =
        " Choix de branchement guidé (filaire / dongle / Bluetooth), réversible ; l'application ne modifie " +
        "rien. Le sujet est la latence d'entrée, pas la cadence : aucune promesse de FPS.";

    public static KeyboardConnectionAdvice Advise(KeyboardConnection connection, UsageScenario scenario)
    {
        switch (connection)
        {
            case KeyboardConnection.Wired:
                return new KeyboardConnectionAdvice(KeyboardConnectionVerdict.WiredLowest, false, scenario,
                    "Clavier filaire (USB) : c'est la latence la plus basse et la plus stable, idéal partout. " +
                    "Rien à changer." + Guidance);

            case KeyboardConnection.Dongle24Ghz:
                return new KeyboardConnectionAdvice(KeyboardConnectionVerdict.DongleNearWired, false, scenario,
                    "Clavier sur dongle 2,4 GHz : sur les claviers de jeu modernes, la latence est très proche du " +
                    "filaire (niveau compétitif). Rien à changer (le filaire reste le plus stable si vous voulez " +
                    "le strict minimum de latence)." + Guidance);

            default: // Bluetooth
                bool competitive = scenario is UsageScenario.Competitive or UsageScenario.Mixed;
                if (competitive)
                {
                    return new KeyboardConnectionAdvice(
                        KeyboardConnectionVerdict.BluetoothCompetitivePreferWiredOrDongle, true, scenario,
                        "Clavier en Bluetooth en contexte compétitif : le Bluetooth ajoute de la latence et la rend " +
                        "plus variable, et la première frappe après une mise en veille peut être retardée ou " +
                        "perdue. Préférez le filaire (USB) ou le dongle 2,4 GHz pour une entrée plus réactive et " +
                        "régulière." + Guidance);
                }

                return new KeyboardConnectionAdvice(KeyboardConnectionVerdict.BluetoothCasualFine, false, scenario,
                    "Clavier en Bluetooth : parfait pour la bureautique et le jeu tranquille (gardez en tête le " +
                    "petit délai possible de la première frappe après une veille). Si vous cherchez la latence la " +
                    "plus basse, passez au filaire ou au dongle 2,4 GHz — sinon rien à changer." + Guidance);
        }
    }
}
