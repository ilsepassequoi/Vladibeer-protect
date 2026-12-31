namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État de Precision Boost Overdrive (PBO) et du Curve Optimizer (processeurs AMD Ryzen).</summary>
public enum PboState
{
    /// <summary>PBO désactivé (limites AMD d'origine).</summary>
    Disabled,
    /// <summary>PBO activé, sans décalage Curve Optimizer.</summary>
    EnabledStock,
    /// <summary>PBO activé avec un décalage de tension Curve Optimizer (par cœur).</summary>
    EnabledWithCurveOptimizer,
    /// <summary>État inconnu / non lu.</summary>
    Unknown
}

/// <summary>Verdict sur Precision Boost Overdrive / Curve Optimizer.</summary>
public enum PboVerdict
{
    /// <summary>Décalage Curve Optimizer NON validé en stabilité : à réduire ou valider (risque réel).</summary>
    BackOffUnvalidatedCurveOptimizer,
    /// <summary>Curve Optimizer validé, refroidissement suffisant : bon réglage, à garder.</summary>
    ValidatedCurveOptimizerFine,
    /// <summary>Curve Optimizer validé mais refroidissement limité : traiter le refroidissement d'abord.</summary>
    CurveOptimizerValidatedButCoolingLimited,
    /// <summary>PBO d'origine, refroidissement suffisant : Curve Optimizer validé possible (optionnel).</summary>
    StockPboOptionalCurveOptimizer,
    /// <summary>PBO activé mais refroidissement limité : les gains sont bridés par la chaleur.</summary>
    PboCoolingLimited,
    /// <summary>PBO désactivé, refroidissement suffisant : activation optionnelle.</summary>
    DisabledOptionalEnableWithCooling,
    /// <summary>PBO désactivé, refroidissement limité : peu à gagner, garder d'origine.</summary>
    DisabledKeepCoolingLimited,
    /// <summary>État inconnu : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de PBO / Curve Optimizer + conseil guidé.</summary>
public sealed record PboAdvice(
    PboVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur PRECISION BOOST OVERDRIVE (PBO) et le CURVE OPTIMIZER des processeurs AMD RYZEN —
/// d'après l'état (désactivé / activé d'origine / activé avec décalage Curve Optimizer), le fait que le
/// refroidissement offre de la marge, et le fait qu'un éventuel décalage Curve Optimizer ait été VALIDÉ en
/// stabilité (spec section CPU/refroidissement + règle de vérité fiche 00).
///
/// <para>Position honnête : PBO relève les LIMITES d'auto-boost d'AMD (PPT/TDC/EDC) pour que le processeur
/// boost plus haut/plus longtemps SI le refroidissement le permet — l'algorithme d'AMD reste aux commandes, ce
/// n'est pas un overclock fixe. Le Curve Optimizer applique un décalage de tension NÉGATIF par cœur : plus de
/// fréquence à tension égale (meilleur boost ET températures plus basses). Mais les gains sont MODESTES et
/// dépendent du refroidissement, et un décalage trop agressif provoque une instabilité SUBTILE (plantages au
/// repos, erreurs WHEA) : il DOIT être validé méthodiquement, cœur par cœur. C'est un réglage avancé OPTIONNEL.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — gain modeste, dépendant du refroidissement, non
/// garanti. Le SEUL changement activement suggéré est de REVENIR en arrière sur un Curve Optimizer non validé
/// (risque de stabilité) ; tout le reste est optionnel/préférence. Distinct de <see cref="UndervoltAdvisor"/>
/// (sous-tension générale CPU/GPU) et de <see cref="GpuOverclockAdvisor"/> (GPU). Réglage avancé guidé (BIOS) et
/// réversible ; l'application ne modifie rien, elle oriente.</para>
/// </summary>
public static class PrecisionBoostOverdriveAdvisor
{
    private const string Guidance =
        " Réglage avancé guidé (BIOS / Ryzen Master) et réversible ; l'application ne modifie rien, elle " +
        "oriente. Gain modeste et dépendant du refroidissement, validation de stabilité indispensable : aucune " +
        "promesse de FPS.";

    public static PboAdvice Advise(PboState state, bool adequateCooling, bool stabilityValidated)
    {
        switch (state)
        {
            case PboState.EnabledWithCurveOptimizer when !stabilityValidated:
                return new PboAdvice(PboVerdict.BackOffUnvalidatedCurveOptimizer, true,
                    "Un décalage Curve Optimizer est actif mais n'a PAS été validé en stabilité : un décalage " +
                    "trop agressif provoque une instabilité subtile (plantages au repos, erreurs WHEA) qui peut " +
                    "passer pour un autre problème. Réduisez le décalage ou validez-le méthodiquement, cœur par " +
                    "cœur (tests de charge ET de repos prolongés)." + Guidance);

            case PboState.EnabledWithCurveOptimizer:
                return adequateCooling
                    ? new PboAdvice(PboVerdict.ValidatedCurveOptimizerFine, false,
                        "PBO + Curve Optimizer validé en stabilité, refroidissement suffisant : bon réglage " +
                        "(meilleur boost à tension plus basse). À garder." + Guidance)
                    : new PboAdvice(PboVerdict.CurveOptimizerValidatedButCoolingLimited, false,
                        "PBO + Curve Optimizer validé, mais le refroidissement limite le boost : traitez d'abord " +
                        "le refroidissement (flux d'air, ventilateurs, pâte thermique) pour libérer le gain." +
                        Guidance);

            case PboState.EnabledStock:
                return adequateCooling
                    ? new PboAdvice(PboVerdict.StockPboOptionalCurveOptimizer, false,
                        "PBO activé d'origine avec de la marge de refroidissement : un Curve Optimizer VALIDÉ est " +
                        "une étape optionnelle pour un meilleur boost et des températures plus basses — avancé, " +
                        "à tester méthodiquement. Rien d'obligatoire." + Guidance)
                    : new PboAdvice(PboVerdict.PboCoolingLimited, false,
                        "PBO activé mais le refroidissement limite les gains : le boost est plafonné par la " +
                        "chaleur. Améliorez le refroidissement avant d'en attendre plus." + Guidance);

            case PboState.Disabled:
                return adequateCooling
                    ? new PboAdvice(PboVerdict.DisabledOptionalEnableWithCooling, false,
                        "PBO désactivé avec de la marge de refroidissement : l'activer (et, à terme, un Curve " +
                        "Optimizer validé) peut étendre le boost pour un gain MODESTE. Purement optionnel et " +
                        "avancé ; l'algorithme d'AMD reste aux commandes." + Guidance)
                    : new PboAdvice(PboVerdict.DisabledKeepCoolingLimited, false,
                        "PBO désactivé et refroidissement limité : il y a peu à gagner (le boost serait bridé par " +
                        "la chaleur) et cela ajoute de la chaleur. Gardez les limites d'origine." + Guidance);

            default:
                return new PboAdvice(PboVerdict.UnknownCannotJudge, false,
                    "État de PBO / Curve Optimizer inconnu (non lu) : impossible de conseiller sans la " +
                    "configuration réelle." + Guidance);
        }
    }
}
