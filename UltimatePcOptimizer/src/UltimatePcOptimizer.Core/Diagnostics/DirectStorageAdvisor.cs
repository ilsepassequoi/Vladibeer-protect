namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'exploitation de DirectStorage (chargement rapide des ressources).</summary>
public enum DirectStorageVerdict
{
    /// <summary>Le jeu n'implémente pas DirectStorage : rien à activer.</summary>
    GameDoesNotUseIt,
    /// <summary>Jeu compatible mais stockage non NVMe : bénéfice limité.</summary>
    SupportedButNotNvme,
    /// <summary>Jeu compatible + NVMe mais pilotes GPU anciens : à mettre à jour.</summary>
    SupportedUpdateDrivers,
    /// <summary>Jeu compatible + NVMe + pilotes à jour : chargement rapide en place.</summary>
    ReadyFastLoading
}

/// <summary>Bilan de DirectStorage + conseil guidé.</summary>
public sealed record DirectStorageAdvice(
    DirectStorageVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur DIRECTSTORAGE (API Windows de chargement rapide des ressources de jeu depuis un SSD
/// NVMe, avec décompression GPU optionnelle), d'après le type de stockage, la prise en charge par le jeu et
/// l'état des pilotes GPU (spec fiche 51 — stockage/chargement + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>DirectStorage accélère le CHARGEMENT des ressources (chargement de niveau, streaming de textures) et
/// réduit les micro-saccades de streaming — ce n'est PAS un levier de cadence : il n'augmente pas les images
/// par seconde d'une scène stable.</item>
/// <item>Il ne s'« active » pas globalement : c'est le MOTEUR DU JEU qui l'implémente. On ne peut pas le forcer
/// depuis Windows.</item>
/// <item>Il tire son bénéfice d'un SSD NVMe ; sur un SSD SATA ou un disque mécanique le gain est réduit voire
/// nul (le vrai levier devient alors le support de stockage, cf. <see cref="GameDriveMediaAdvisor"/>).</item>
/// <item>La décompression GPU suppose des pilotes graphiques à jour.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le sujet est les TEMPS DE CHARGEMENT et les
/// saccades de streaming, pas la cadence. Le changement n'est suggéré que pour mettre à jour les pilotes GPU
/// quand tout le reste est en place. Distinct de <see cref="GameDriveMediaAdvisor"/> (type de support) et de
/// <see cref="ShaderCacheAdvisor"/> (cache de shaders). Guidé (installer le jeu sur un NVMe, garder les pilotes
/// à jour) ; l'application ne modifie rien.</para>
/// </summary>
public static class DirectStorageAdvisor
{
    private const string Guidance =
        " Guidé (installer le jeu sur un SSD NVMe, garder les pilotes GPU à jour) ; l'application ne modifie " +
        "rien. Le sujet est les temps de chargement et les saccades de streaming, pas la cadence : aucune " +
        "promesse de FPS.";

    public static DirectStorageAdvice Advise(bool nvmeSsd, bool gameSupportsDirectStorage, bool gpuDriversCurrent)
    {
        if (!gameSupportsDirectStorage)
        {
            return new DirectStorageAdvice(DirectStorageVerdict.GameDoesNotUseIt, false,
                "Ce jeu n'implémente pas DirectStorage : il n'y a rien à activer — c'est le moteur du jeu qui " +
                "doit le prendre en charge, on ne peut pas le forcer depuis Windows." + Guidance);
        }

        if (!nvmeSsd)
        {
            return new DirectStorageAdvice(DirectStorageVerdict.SupportedButNotNvme, false,
                "Le jeu prend en charge DirectStorage, mais le stockage n'est pas un SSD NVMe : le bénéfice est " +
                "limité (chargement et streaming surtout accélérés sur NVMe). Le vrai levier ici est le support " +
                "de stockage — installer le jeu sur un SSD NVMe." + Guidance);
        }

        if (!gpuDriversCurrent)
        {
            return new DirectStorageAdvice(DirectStorageVerdict.SupportedUpdateDrivers, true,
                "Jeu compatible DirectStorage et stockage NVMe en place, mais les pilotes GPU semblent anciens : " +
                "mettez-les à jour pour que la décompression GPU fonctionne correctement et que le chargement en " +
                "profite pleinement." + Guidance);
        }

        return new DirectStorageAdvice(DirectStorageVerdict.ReadyFastLoading, false,
            "Jeu compatible DirectStorage, stockage NVMe et pilotes GPU à jour : tout est en place pour un " +
            "chargement rapide des ressources et moins de saccades de streaming. Rien a changer." + Guidance);
    }
}
