namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le CHOIX du moteur d'encodage (matériel vs logiciel), distinct du préréglage.</summary>
public enum EncoderSelectionVerdict
{
    /// <summary>Encodeur matériel disponible, x264 actif, CPU serré, PC unique : passer au matériel (NVENC/AMF/QSV).</summary>
    SwitchToHardwareEncoder,
    /// <summary>Encodeur matériel disponible, déjà actif : bon défaut sur un PC unique. À garder.</summary>
    HardwareEncoderGoodChoice,
    /// <summary>Encodeur matériel disponible mais x264 assumé (CPU en marge ou setup dédié) : choix légitime.</summary>
    SoftwareDeliberateChoiceOk,
    /// <summary>Pas d'encodeur matériel, x264 obligatoire et CPU serré : le moteur ne change pas, soulager le CPU ailleurs.</summary>
    SoftwareOnlyManageCpuLoad,
    /// <summary>Pas d'encodeur matériel, x264 obligatoire et setup suffisant : adéquat.</summary>
    SoftwareOnlyAdequate
}

/// <summary>Bilan du choix du moteur d'encodage + conseil guidé.</summary>
public sealed record EncoderSelectionAdvice(
    EncoderSelectionVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le CHOIX DU MOTEUR D'ENCODAGE — encodeur MATÉRIEL (NVENC / AMF / QuickSync) vs
/// LOGICIEL (x264) — d'après qu'un encodeur matériel soit DISPONIBLE, que l'on encode actuellement en x264
/// logiciel, que le CPU soit SERRÉ pendant le jeu, et qu'il s'agisse d'un montage de diffusion DÉDIÉ (second PC
/// / capacité réservée) — spec fiches 76/78 (streaming) + règle de vérité fiche 00.
///
/// <para>Position honnête : c'est le choix du MOTEUR, distinct du PRÉRÉGLAGE (celui-ci relève de
/// <see cref="EncoderPresetAdvisor"/>). Un encodeur matériel déporte l'encodage sur une PUCE DÉDIÉE et rend le
/// CPU au jeu ; les encodeurs matériels récents (NVENC Turing+, AMF, QSV modernes) sont très proches de x264 à
/// débit égal. x264 logiciel donne la meilleure qualité par débit sur des préréglages lents, mais prend sur le
/// CPU du jeu : c'est un choix assumé pour un CPU avec de la marge ou un second PC d'encodage. Sur un PC unique
/// au CPU serré, le matériel est le défaut raisonnable.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — passer au matériel LIBÈRE du CPU et peut réduire
/// les saccades / le retard d'encodage, mais n'« ajoute » pas d'images par seconde. Un seul changement est
/// jamais suggéré (passer au matériel), et seulement quand les conditions l'indiquent. Complète
/// <see cref="EncoderPresetAdvisor"/> (préréglage) et <see cref="StreamHealthAdvisor"/> (où est le goulot).
/// Réglage guidé (paramètres de sortie d'OBS/Streamlabs), réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class EncoderSelectionAdvisor
{
    private const string Guidance =
        " Réglage guidé (paramètres de sortie d'OBS/Streamlabs), réversible ; l'application ne modifie rien. " +
        "Passer au matériel libère du CPU, cela n'ajoute pas d'images par seconde : aucune promesse de FPS.";

    public static EncoderSelectionAdvice Advise(
        bool hardwareEncoderAvailable,
        bool currentlyUsingSoftwareX264,
        bool cpuTightDuringGameplay,
        bool dedicatedStreamingSetup)
    {
        if (!hardwareEncoderAvailable)
        {
            // Sans encodeur matériel, x264 logiciel est imposé : le moteur ne peut pas changer.
            return cpuTightDuringGameplay && !dedicatedStreamingSetup
                ? new EncoderSelectionAdvice(EncoderSelectionVerdict.SoftwareOnlyManageCpuLoad, false,
                    "Aucun encodeur matériel disponible : x264 logiciel est le seul moteur possible, et le CPU est " +
                    "serré par le jeu. Le choix de moteur ne change donc rien ici ; soulagez plutôt le CPU via le " +
                    "préréglage (`EncoderPresetAdvisor`), une résolution de sortie plus basse ou un plafond " +
                    "d'images, et situez le goulot avec `StreamHealthAdvisor`." + Guidance)
                : new EncoderSelectionAdvice(EncoderSelectionVerdict.SoftwareOnlyAdequate, false,
                    "Aucun encodeur matériel disponible : x264 logiciel est le seul moteur, et votre configuration " +
                    "l'encaisse (CPU avec de la marge ou montage dédié). Rien à changer côté moteur ; ajustez au " +
                    "besoin le préréglage (`EncoderPresetAdvisor`)." + Guidance);
        }

        if (currentlyUsingSoftwareX264)
        {
            return cpuTightDuringGameplay && !dedicatedStreamingSetup
                ? new EncoderSelectionAdvice(EncoderSelectionVerdict.SwitchToHardwareEncoder, true,
                    "Un encodeur matériel (NVENC / AMF / QuickSync) est disponible, vous encodez en x264 logiciel " +
                    "et le CPU est serré par le jeu sur un PC unique : passez à l'encodeur matériel. Il déporte " +
                    "l'encodage sur une puce dédiée, rend le CPU au jeu, et sa qualité à débit égal est très " +
                    "proche de x264 sur les puces récentes." + Guidance)
                : new EncoderSelectionAdvice(EncoderSelectionVerdict.SoftwareDeliberateChoiceOk, false,
                    "Un encodeur matériel est disponible mais vous restez en x264 logiciel, et votre configuration " +
                    "l'assume (CPU avec de la marge ou second PC d'encodage) : c'est un choix légitime si vous " +
                    "visez la meilleure qualité par débit. Surveillez simplement les pics de charge CPU en jeu." + Guidance);
        }

        return new EncoderSelectionAdvice(EncoderSelectionVerdict.HardwareEncoderGoodChoice, false,
            "Vous utilisez déjà l'encodeur matériel (NVENC / AMF / QuickSync) : c'est le défaut raisonnable sur un " +
            "PC unique, car il laisse le CPU au jeu. À garder ; réglez la qualité via le préréglage " +
            "(`EncoderPresetAdvisor`)." + Guidance);
    }
}
