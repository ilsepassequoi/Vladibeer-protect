namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le port d'affichage utilisé sur un ordinateur de bureau à GPU dédié.</summary>
public enum DisplayOutputPortVerdict
{
    /// <summary>Portable : le routage GPU se règle ailleurs (MUX / préférence Windows).</summary>
    LaptopDeferToMux,
    /// <summary>Poste fixe sans GPU dédié : la sortie intégrée est la seule option.</summary>
    NoDiscreteGpuNothingToDo,
    /// <summary>Poste fixe : l'écran est bien piloté par le GPU dédié.</summary>
    DiscreteGpuDrivingDisplayCorrect,
    /// <summary>Poste fixe : GPU dédié présent mais écran piloté par l'intégré — rebrancher le câble.</summary>
    DiscreteGpuButIntegratedDrivingReconnect
}

/// <summary>Bilan du port d'affichage + conseil guidé.</summary>
public sealed record DisplayOutputPortAdvice(
    DisplayOutputPortVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le PORT D'AFFICHAGE physique d'un ordinateur de BUREAU à GPU dédié, d'après le type
/// de machine (portable ou fixe), la présence d'un GPU dédié, et le fait que l'adaptateur qui pilote
/// réellement l'écran soit le GPU intégré (spec fiche 20 — identification GPU + règle de vérité fiche 00).
///
/// <para>Il vise une erreur de câblage très courante sur les tours montées : le câble de l'écran est branché
/// sur la sortie vidéo de la CARTE MÈRE (GPU intégré) au lieu des ports de la CARTE GRAPHIQUE DÉDIÉE. L'écran
/// tourne alors sur l'intégré pendant que le GPU dédié, plus puissant, reste inutilisé — une perte réelle et
/// souvent importante, pas un placebo. Le correctif est PHYSIQUE : déplacer le câble vers les ports du GPU
/// dédié (en général plus bas, sur la carte d'extension).</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée — mais on dit clairement qu'un écran
/// laissé sur l'intégré alors qu'un GPU dédié est présent est une perte réelle, souvent importante. Certains
/// montages utilisent volontairement la sortie de la carte mère (pas de GPU dédié, ou cas d'encodage/multi-GPU
/// particuliers) : le conseil ne se déclenche donc QUE si un GPU dédié est présent ET que l'écran est piloté
/// par l'intégré. Distinct de <see cref="MuxSwitchAdvisor"/> (commutateur matériel d'un PORTABLE) et de
/// <see cref="GpuPreferenceAdvisor"/> (préférence logicielle par application sous Windows) : ici, le CÂBLAGE
/// d'un poste fixe. Le changement reste guidé (déplacer le câble) ; l'application ne touche à aucun matériel.</para>
/// </summary>
public static class DisplayOutputPortAdvisor
{
    private const string Guidance =
        " Correctif PHYSIQUE et réversible (déplacer le câble de l'écran) ; l'application ne touche à aucun " +
        "matériel. Aucune promesse de FPS chiffrée.";

    public static DisplayOutputPortAdvice Advise(
        bool isLaptop, bool discreteGpuPresent, bool activeDisplayAdapterIsIntegrated)
    {
        if (isLaptop)
        {
            return new DisplayOutputPortAdvice(DisplayOutputPortVerdict.LaptopDeferToMux, false,
                "Machine portable : le choix du GPU qui pilote l'affichage ne se règle pas par un câble ici, mais " +
                "par le commutateur MUX et/ou la préférence de GPU par application sous Windows." + Guidance);
        }

        if (!discreteGpuPresent)
        {
            return new DisplayOutputPortAdvice(DisplayOutputPortVerdict.NoDiscreteGpuNothingToDo, false,
                "Poste fixe sans GPU dédié : la sortie vidéo de la carte mère (graphique intégré) est la seule " +
                "option. Rien à rebrancher." + Guidance);
        }

        if (activeDisplayAdapterIsIntegrated)
        {
            return new DisplayOutputPortAdvice(DisplayOutputPortVerdict.DiscreteGpuButIntegratedDrivingReconnect, true,
                "Un GPU dédié est présent, mais l'écran est piloté par le graphique INTÉGRÉ : le câble est très " +
                "probablement branché sur la sortie vidéo de la carte mère. Déplacez-le vers les ports de la carte " +
                "graphique dédiée (en général plus bas, sur la carte d'extension). Laisser l'écran sur l'intégré " +
                "alors qu'un GPU dédié est disponible est une perte réelle, souvent importante — ce n'est pas un " +
                "placebo." + Guidance);
        }

        return new DisplayOutputPortAdvice(DisplayOutputPortVerdict.DiscreteGpuDrivingDisplayCorrect, false,
            "L'écran est bien piloté par le GPU dédié : le câblage est correct, rien à changer." + Guidance);
    }
}
