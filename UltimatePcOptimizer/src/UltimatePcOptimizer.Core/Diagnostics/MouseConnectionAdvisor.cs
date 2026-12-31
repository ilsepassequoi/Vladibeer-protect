using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Mode de connexion d'une souris.</summary>
public enum MouseConnection
{
    /// <summary>Filaire (USB).</summary>
    Wired,
    /// <summary>Dongle sans fil propriétaire 2,4 GHz.</summary>
    Dongle24Ghz,
    /// <summary>Bluetooth.</summary>
    Bluetooth
}

/// <summary>Verdict sur la latence de connexion d'une souris.</summary>
public enum MouseConnectionVerdict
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

/// <summary>Bilan de la connexion souris + conseil guidé.</summary>
public sealed record MouseConnectionAdvice(
    MouseConnectionVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le MODE DE CONNEXION d'une souris, du plus bas au plus variable en latence : filaire
/// (USB) &lt; dongle propriétaire 2,4 GHz &lt; Bluetooth, selon le scénario (spec fiche 67 — périphériques
/// d'entrée + règle de vérité fiche 00). Analogue souris de <see cref="ControllerConnectionAdvisor"/> ; distinct
/// de <see cref="MouseInputAdvisor"/> (taux de scrutation / DPI de la souris) : ici c'est le LIEN de la souris.
///
/// <para>Position honnête, à jour :
/// <list type="bullet">
/// <item>Le filaire offre la latence la plus basse et la plus stable ; le dongle 2,4 GHz des souris de jeu
/// modernes en est très proche (niveau compétitif — on ne dénigre pas le sans-fil 2,4 GHz actuel).</item>
/// <item>Le Bluetooth ajoute de la latence et la rend plus variable (économies d'énergie, interférences) :
/// parfait au bureau / en jeu tranquille, à éviter en compétition → préférer alors le filaire ou le dongle.</item>
/// <item>C'est un choix de BRANCHEMENT, réversible en un instant ; aucune cadence en jeu n'est en cause.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la latence d'entrée, pas la
/// cadence. Le changement n'est suggéré que pour une souris en Bluetooth en contexte compétitif/mixte. Réglage
/// guidé (mode de branchement de la souris) ; l'application ne modifie rien. Le scénario n'ajuste que la
/// formulation pour le Bluetooth.</para>
/// </summary>
public static class MouseConnectionAdvisor
{
    private const string Guidance =
        " Choix de branchement guidé (filaire / dongle / Bluetooth), réversible ; l'application ne modifie " +
        "rien. Le sujet est la latence d'entrée, pas la cadence : aucune promesse de FPS.";

    public static MouseConnectionAdvice Advise(MouseConnection connection, UsageScenario scenario)
    {
        switch (connection)
        {
            case MouseConnection.Wired:
                return new MouseConnectionAdvice(MouseConnectionVerdict.WiredLowest, false, scenario,
                    "Souris filaire (USB) : c'est la latence la plus basse et la plus stable, idéal partout. " +
                    "Rien à changer." + Guidance);

            case MouseConnection.Dongle24Ghz:
                return new MouseConnectionAdvice(MouseConnectionVerdict.DongleNearWired, false, scenario,
                    "Souris sur dongle 2,4 GHz : sur les souris de jeu modernes, la latence est très proche du " +
                    "filaire (niveau compétitif). Rien à changer (le filaire reste le plus stable si vous voulez " +
                    "le strict minimum de latence). Astuce : rapprochez le récepteur via une rallonge USB posée " +
                    "sur le bureau pour limiter les coupures." + Guidance);

            default: // Bluetooth
                bool competitive = scenario is UsageScenario.Competitive or UsageScenario.Mixed;
                if (competitive)
                {
                    return new MouseConnectionAdvice(
                        MouseConnectionVerdict.BluetoothCompetitivePreferWiredOrDongle, true, scenario,
                        "Souris en Bluetooth en contexte compétitif : le Bluetooth ajoute de la latence et la rend " +
                        "plus variable (économies d'énergie, interférences). Préférez le filaire (USB) ou le " +
                        "dongle 2,4 GHz pour un pointage plus réactif et régulier." + Guidance);
                }

                return new MouseConnectionAdvice(MouseConnectionVerdict.BluetoothCasualFine, false, scenario,
                    "Souris en Bluetooth : parfait au bureau et pour jouer tranquille. Si vous cherchez la latence " +
                    "la plus basse, passez au filaire ou au dongle 2,4 GHz — sinon rien à changer." + Guidance);
        }
    }
}
