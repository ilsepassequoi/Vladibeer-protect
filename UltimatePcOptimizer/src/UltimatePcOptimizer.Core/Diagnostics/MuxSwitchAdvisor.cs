using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Mode d'affichage d'un portable à GPU commutable (MUX).</summary>
public enum MuxMode
{
    /// <summary>Hybride (Optimus) : le dGPU rend, l'iGPU alimente la dalle.</summary>
    Hybrid,
    /// <summary>Discret (MUX) : le dGPU alimente directement la dalle.</summary>
    Discrete
}

/// <summary>Verdict sur le commutateur MUX d'un portable.</summary>
public enum MuxSwitchVerdict
{
    /// <summary>Pas de commutateur MUX (fixe, ou portable sans MUX / Advanced Optimus dynamique).</summary>
    NoMuxSwitch,
    /// <summary>Discret sur secteur : chemin d'affichage optimal.</summary>
    DiscreteOnAcOptimal,
    /// <summary>Hybride sur secteur en jeu : envisager le mode discret.</summary>
    HybridOnAcConsiderDiscrete,
    /// <summary>Hybride sur batterie : le bon choix (autonomie).</summary>
    HybridOnBatteryKeep,
    /// <summary>Discret sur batterie : vide l'accu, repli hybride conseillé.</summary>
    DiscreteOnBatteryReconsider
}

/// <summary>Bilan du commutateur MUX + conseil guidé.</summary>
public sealed record MuxSwitchAdvice(
    MuxSwitchVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le COMMUTATEUR MUX d'un ordinateur PORTABLE à GPU commutable — mode HYBRIDE (Optimus :
/// le dGPU rend et l'iGPU relaie l'image à la dalle) vs mode DISCRET (le dGPU alimente directement la dalle) —
/// d'après la présence d'un MUX, le mode courant, la source d'alimentation et le scénario (spec fiche 20 —
/// GPU/portable + règle de vérité fiche 00). DISTINCT de <see cref="GpuPreferenceAdvisor"/>, qui assigne un GPU
/// par APPLICATION dans Windows : ici c'est le CHEMIN d'affichage matériel.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le mode discret (MUX) alimente la dalle directement depuis le dGPU : latence plus basse, fonctions
/// complètes (VRR native type G-Sync), parfois un peu plus de performance — MAIS plus de consommation, à
/// réserver au secteur.</item>
/// <item>Le mode hybride économise la batterie (l'iGPU relaie l'image) au prix d'un petit surcoût/latence et
/// de certaines fonctions bridées : c'est le bon choix sur batterie.</item>
/// <item>Changer de mode demande en général un redémarrage ; tous les portables n'ont pas de MUX (certains
/// gèrent la bascule dynamiquement, « Advanced Optimus »).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la latence/les fonctions
/// d'affichage vs l'autonomie, pas un gain de cadence garanti. Le changement n'est suggéré que pour un portable
/// en hybride qui joue SUR SECTEUR. Réglage guidé (appli du constructeur : Armoury Crate, Lenovo Vantage,
/// NVIDIA App...) ; l'application ne modifie rien. Le scénario n'ajuste que la formulation.</para>
/// </summary>
public static class MuxSwitchAdvisor
{
    private const string Guidance =
        " Changement guidé (appli du constructeur, redémarrage en général nécessaire) ; l'application ne " +
        "modifie rien. Le sujet est la latence/les fonctions d'affichage vs l'autonomie, pas la cadence : " +
        "aucune promesse de FPS.";

    public static MuxSwitchAdvice Advise(bool hasMuxSwitch, MuxMode currentMode, bool onAcPower, UsageScenario scenario)
    {
        if (!hasMuxSwitch)
        {
            return new MuxSwitchAdvice(MuxSwitchVerdict.NoMuxSwitch, false, scenario,
                "Pas de commutateur MUX à régler ici : poste fixe, ou portable sans MUX / à bascule dynamique " +
                "(« Advanced Optimus ») qui gère seul le chemin d'affichage. Rien a changer manuellement." +
                Guidance);
        }

        if (onAcPower)
        {
            if (currentMode == MuxMode.Discrete)
            {
                return new MuxSwitchAdvice(MuxSwitchVerdict.DiscreteOnAcOptimal, false, scenario,
                    "Mode discret (MUX) sur secteur : la dalle est alimentée directement par le dGPU — latence " +
                    "plus basse et fonctions complètes (VRR native). C'est le chemin d'affichage optimal pour " +
                    "le jeu. Rien a changer." + Guidance);
            }

            string competitiveNote = scenario is UsageScenario.Competitive or UsageScenario.Mixed
                ? " En compétition, ce chemin direct et la VRR native sont particulièrement utiles."
                : string.Empty;

            return new MuxSwitchAdvice(MuxSwitchVerdict.HybridOnAcConsiderDiscrete, true, scenario,
                "Mode hybride (Optimus) sur secteur en jeu : basculer en mode discret (MUX) fait alimenter la " +
                "dalle directement par le dGPU (latence plus basse, fonctions complètes comme la VRR native), " +
                "au prix d'une consommation plus élevée — acceptable sur secteur." + competitiveNote + Guidance);
        }

        // Sur batterie
        if (currentMode == MuxMode.Discrete)
        {
            return new MuxSwitchAdvice(MuxSwitchVerdict.DiscreteOnBatteryReconsider, false, scenario,
                "Mode discret (MUX) sur batterie : il vide l'accu rapidement car l'iGPU est contourné. Si vous " +
                "n'êtes pas branché, repasser en hybride ménage l'autonomie (le mode discret reste réservé au " +
                "secteur)." + Guidance);
        }

        return new MuxSwitchAdvice(MuxSwitchVerdict.HybridOnBatteryKeep, false, scenario,
            "Mode hybride (Optimus) sur batterie : c'est le bon choix, l'iGPU relaie l'image et ménage " +
            "l'autonomie. Gardez l'hybride tant que vous n'êtes pas sur secteur." + Guidance);
    }
}
