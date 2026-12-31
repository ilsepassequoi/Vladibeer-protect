using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Type de connexion d'un casque/sortie audio.</summary>
public enum AudioConnectionType
{
    /// <summary>Filaire (jack 3,5 mm ou USB).</summary>
    Wired,
    /// <summary>Sans fil par dongle 2,4 GHz dédié.</summary>
    Wireless24Ghz,
    /// <summary>Bluetooth.</summary>
    Bluetooth
}

/// <summary>Verdict sur la connexion audio du casque.</summary>
public enum HeadsetAudioConnectionVerdict
{
    /// <summary>Filaire : latence la plus basse.</summary>
    WiredLowestLatency,
    /// <summary>Dongle 2,4 GHz : latence pratiquement imperceptible.</summary>
    Wireless24GhzLowLatency,
    /// <summary>Bluetooth hors compétition, sans micro : convenable.</summary>
    BluetoothCasualAcceptable,
    /// <summary>Bluetooth en compétition : préférer filaire ou dongle 2,4 GHz.</summary>
    BluetoothCompetitivePreferWiredOrDongle,
    /// <summary>Bluetooth avec micro : le profil mains-libres effondre la qualité de lecture.</summary>
    BluetoothMicCollapsesQuality
}

/// <summary>Bilan de connexion audio + conseil guidé.</summary>
public sealed record HeadsetAudioConnectionAdvice(
    HeadsetAudioConnectionVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le TYPE DE CONNEXION de la sortie audio / du casque (filaire, dongle 2,4 GHz,
/// Bluetooth), d'après la connexion, l'usage du micro et le scénario (spec fiche — audio + règle de vérité
/// fiche 00).
///
/// <para>Repères honnêtes :
/// <list type="bullet">
/// <item>Filaire : latence pratiquement imperceptible — la référence.</item>
/// <item>Dongle 2,4 GHz dédié : latence très basse, de fait imperceptible en jeu.</item>
/// <item>Bluetooth : ajoute une latence audio notable (variable selon le codec) ; convenable pour la musique
/// ou le jeu détendu, mais peut désynchroniser les repères sonores rapides. Des codecs à faible latence
/// (aptX LL, LC3) aident, à condition que les DEUX extrémités les gèrent.</item>
/// <item>Micro en Bluetooth classique : activer le micro bascule sur un profil mains-libres (HFP/HSP) qui
/// effondre la qualité de lecture (son étroit) — on ne peut pas avoir bon son ET micro en même temps. Pour la
/// voix + un bon son de jeu, le filaire ou un dongle 2,4 GHz évite ce compromis.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de LATENCE et de QUALITÉ AUDIO, pas
/// de cadence de rendu. Parallèle à <see cref="ControllerConnectionAdvisor"/> (latence d'ENTRÉE des manettes),
/// mais domaine distinct (audio) avec en plus la bascule micro HFP/HSP propre au Bluetooth ; distinct aussi de
/// <see cref="SpatialAudioAdvisor"/> (traitement surround). Choix de branchement réversible ; guidé,
/// l'application ne modifie rien.</para>
/// </summary>
public static class HeadsetAudioConnectionAdvisor
{
    private const string Guidance =
        " Choix de branchement réversible ; guidé, l'application ne modifie rien. Le sujet est la latence et la " +
        "qualité audio, pas la cadence de rendu : aucune promesse de FPS.";

    public static HeadsetAudioConnectionAdvice Advise(
        AudioConnectionType connection, bool micInUse, UsageScenario scenario)
    {
        switch (connection)
        {
            case AudioConnectionType.Wired:
                return new HeadsetAudioConnectionAdvice(HeadsetAudioConnectionVerdict.WiredLowestLatency, false,
                    "Casque filaire (jack ou USB) : latence audio pratiquement imperceptible — la référence. " +
                    "Rien à changer." + Guidance);

            case AudioConnectionType.Wireless24Ghz:
                return new HeadsetAudioConnectionAdvice(HeadsetAudioConnectionVerdict.Wireless24GhzLowLatency, false,
                    "Casque sans fil par dongle 2,4 GHz dédié : latence très basse, de fait imperceptible en jeu, " +
                    "et le micro garde sa qualité. Bon compromis, rien à changer." + Guidance);

            case AudioConnectionType.Bluetooth:
            default:
                if (micInUse)
                {
                    return new HeadsetAudioConnectionAdvice(HeadsetAudioConnectionVerdict.BluetoothMicCollapsesQuality, true,
                        "Casque Bluetooth avec le micro utilisé : en Bluetooth classique, activer le micro bascule " +
                        "sur un profil mains-libres qui effondre la qualité de lecture (son étroit). Pour avoir bon " +
                        "son ET micro en même temps, préférez un casque filaire ou un dongle 2,4 GHz." + Guidance);
                }

                if (scenario is UsageScenario.Competitive or UsageScenario.Mixed)
                {
                    return new HeadsetAudioConnectionAdvice(HeadsetAudioConnectionVerdict.BluetoothCompetitivePreferWiredOrDongle, true,
                        "Casque Bluetooth en usage compétitif : la latence audio ajoutée peut désynchroniser des " +
                        "repères sonores rapides (pas, tirs). Préférez un casque filaire ou un dongle 2,4 GHz ; à " +
                        "défaut, un codec à faible latence (aptX LL, LC3) pris en charge des deux côtés aide." +
                        Guidance);
                }

                return new HeadsetAudioConnectionAdvice(HeadsetAudioConnectionVerdict.BluetoothCasualAcceptable, false,
                    "Casque Bluetooth en usage détendu, sans micro : convenable. Il y a un peu de latence audio, " +
                    "sans gêne pour la musique ou le jeu relâché ; rien à changer sans besoin particulier." +
                    Guidance);
        }
    }
}
