namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le tampon de relecture du LOGICIEL de capture (p. ex. OBS « Replay Buffer »).</summary>
public enum ReplayBufferVerdict
{
    /// <summary>Désactivé : rien ne tourne, aucun surcoût.</summary>
    OffNothingRunning,
    /// <summary>Actif, clips utilisés, déjà en stream/enregistrement : réutilise l'encodage, surtout de la RAM. À garder.</summary>
    OnAndUsedRidesEncodeKeep,
    /// <summary>Actif, clips utilisés, sans autre sortie : encodage dédié (comme la relecture du pilote). Compromis juste.</summary>
    OnAndUsedDedicatedEncodeKeep,
    /// <summary>Actif mais clips jamais sauvegardés : tient de la RAM (et parfois un encodage) pour rien — couper.</summary>
    OnButUnusedDisable
}

/// <summary>Bilan du tampon de relecture logiciel + conseil guidé.</summary>
public sealed record ReplayBufferAdvice(
    ReplayBufferVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le TAMPON DE RELECTURE du LOGICIEL de capture (le « Replay Buffer » d'OBS et
/// équivalents), qui garde en mémoire les dernières secondes/minutes pour enregistrer un clip APRÈS COUP, selon
/// son activation, l'usage réel des clips et le fait d'être déjà en train de diffuser/enregistrer (spec fiche 68
/// — overlays/capture, fiches 76/78 — stream + règle de vérité fiche 00).
///
/// <para>Position honnête, propre au logiciel (différente du pilote) :
/// <list type="bullet">
/// <item>Le tampon occupe de la RAM proportionnelle à sa durée et à son débit (durée × débit).</item>
/// <item>Si vous DIFFUSEZ ou ENREGISTREZ déjà, le tampon réutilise le MÊME encodage de sortie : le surcoût est
/// surtout de la RAM, très peu de CPU/GPU en plus.</item>
/// <item>Si vous le lancez SEUL (sans diffuser ni enregistrer), le logiciel encode uniquement pour lui — un
/// encodage dédié, comparable à la relecture instantanée du pilote.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; c'est une commodité de fond, pas un gain de
/// cadence. Le changement n'est suggéré que si le tampon est actif mais que vous ne sauvegardez jamais de clip
/// (il tient alors de la RAM, et parfois un encodage, pour rien). Distinct de <see cref="InstantReplayAdvisor"/>
/// (relecture du PILOTE GPU : NVIDIA ShadowPlay / AMD ReLive) et de <see cref="BrowserSourceAdvisor"/> (coût des
/// sources navigateur). Réglage guidé (options du logiciel de capture) ; l'application ne modifie rien.</para>
/// </summary>
public static class ReplayBufferAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du logiciel de capture : activation et durée du tampon de relecture), " +
        "réversible ; l'application ne modifie rien. C'est une commodité de fond, pas un gain de cadence : " +
        "aucune promesse de FPS.";

    public static ReplayBufferAdvice Advise(bool replayBufferEnabled, bool clipsActuallyUsed,
        bool alreadyStreamingOrRecording)
    {
        if (!replayBufferEnabled)
        {
            return new ReplayBufferAdvice(ReplayBufferVerdict.OffNothingRunning, false,
                "Le tampon de relecture est désactivé : rien ne tourne en fond, aucun surcoût. Si vous voulez " +
                "pouvoir enregistrer un clip après coup, activez-le ; il revient le moins cher quand vous diffusez " +
                "ou enregistrez déjà (il réutilise alors le même encodage, surtout de la RAM en plus)." + Guidance);
        }

        if (!clipsActuallyUsed)
        {
            return new ReplayBufferAdvice(ReplayBufferVerdict.OnButUnusedDisable, true,
                "Le tampon de relecture est actif mais vous ne sauvegardez jamais de clip : il tient en mémoire " +
                "les dernières secondes/minutes (RAM proportionnelle à durée × débit), et s'il tourne sans que " +
                "vous diffusiez ni enregistriez, il encode aussi pour rien. Coupez-le tant que vous ne vous en " +
                "servez pas, ou réduisez fortement sa durée." + Guidance);
        }

        if (alreadyStreamingOrRecording)
        {
            return new ReplayBufferAdvice(ReplayBufferVerdict.OnAndUsedRidesEncodeKeep, false,
                "Le tampon de relecture est actif, vous vous en servez, et vous diffusez/enregistrez déjà : il " +
                "réutilise le même encodage de sortie, donc le surcoût est surtout de la RAM (durée × débit), très " +
                "peu de CPU/GPU en plus. À garder ; si la mémoire est juste, raccourcissez la durée du tampon." + Guidance);
        }

        return new ReplayBufferAdvice(ReplayBufferVerdict.OnAndUsedDedicatedEncodeKeep, false,
            "Le tampon de relecture est actif et utilisé, mais vous ne diffusez ni n'enregistrez par ailleurs : " +
            "le logiciel encode uniquement pour le tampon — un encodage dédié, comparable à la relecture " +
            "instantanée du pilote. Compromis juste puisque vous sauvegardez des clips ; pour l'alléger, réduisez " +
            "la durée du tampon ou envisagez la relecture du pilote GPU si elle vous suffit." + Guidance);
    }
}
