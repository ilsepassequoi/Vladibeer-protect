namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la politique de cache d'écriture du disque.</summary>
public enum WriteCachingVerdict
{
    /// <summary>Cache d'écriture actif, vidage non désactivé : défaut sûr, rien à faire.</summary>
    CachingOnFlushingOnSafeDefault,
    /// <summary>Cache d'écriture désactivé : le réactiver (défaut normal pour la performance).</summary>
    EnableWriteCaching,
    /// <summary>Vidage du cache désactivé sans alimentation de secours : le réactiver (risque).</summary>
    FlushingDisabledRiskyReenable,
    /// <summary>Vidage du cache désactivé avec secours : compromis acceptable, risque connu.</summary>
    FlushingDisabledWithBackupAcceptable
}

/// <summary>Bilan de la politique de cache d'écriture + conseil guidé.</summary>
public sealed record WriteCachingAdvice(
    WriteCachingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la POLITIQUE DE CACHE D'ÉCRITURE du disque (Gestionnaire de périphériques →
/// disque → Stratégies : « Activer le cache en écriture » et « Désactiver le vidage du cache d'écriture
/// Windows ») d'après l'état du cache d'écriture, la désactivation du vidage (write-cache buffer flushing) et
/// la présence d'une alimentation de secours (onduleur/batterie) — spec fiche 47 (stockage) + règle de vérité
/// fiche 00.
///
/// <para>Position honnête (anti-placebo + sécurité) :
/// <list type="bullet">
/// <item>Le cache d'écriture ACTIVÉ est le défaut sensé (performance d'écriture) et l'est déjà sur la plupart
/// des disques.</item>
/// <item>Désactiver le « vidage du cache d'écriture Windows » peut donner un petit gain de débit d'écriture
/// MAIS expose à la perte / corruption de données en cas de coupure de courant (Windows ne force plus les
/// vidages). À ne garder QUE sur une machine protégée par onduleur/batterie.</item>
/// <item>Pour un joueur sur un ordinateur de bureau, ce n'est PAS un réglage « gaming » : le gain est minime
/// et sans effet sur les FPS ni le ressenti en jeu, et le risque de corruption n'en vaut pas la peine.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — cela ne touche que le débit d'écriture.
/// Réglage Windows (Gestionnaire de périphériques) guidé et réversible ; l'application ne modifie rien.
/// Distinct de <see cref="StorageOptimizeAdvisor"/> (TRIM / défragmentation).</para>
/// </summary>
public static class WriteCachingAdvisor
{
    private const string Guidance =
        " Réglage Windows (Gestionnaire de périphériques) guidé et réversible ; l'application ne modifie rien. " +
        "Cela ne touche que le débit d'écriture, pas la cadence : aucune promesse de FPS.";

    public static WriteCachingAdvice Advise(
        bool writeCachingEnabled, bool bufferFlushingDisabled, bool hasBatteryBackup)
    {
        if (!writeCachingEnabled)
        {
            return new WriteCachingAdvice(WriteCachingVerdict.EnableWriteCaching, true,
                "Cache d'écriture désactivé : le réactiver est le défaut normal pour la performance d'écriture, " +
                "sauf raison précise (par exemple un disque amovible que l'on retire sans « éjecter »)." +
                Guidance);
        }

        if (!bufferFlushingDisabled)
        {
            return new WriteCachingAdvice(WriteCachingVerdict.CachingOnFlushingOnSafeDefault, false,
                "Cache d'écriture actif et vidage du cache non désactivé : c'est le défaut sûr, rien à faire. " +
                "Ne désactivez pas le vidage « pour gagner en performance » — le gain est minime et risque la " +
                "corruption en cas de coupure." + Guidance);
        }

        if (hasBatteryBackup)
        {
            return new WriteCachingAdvice(WriteCachingVerdict.FlushingDisabledWithBackupAcceptable, false,
                "Vidage du cache d'écriture désactivé, mais la machine a une alimentation de secours " +
                "(onduleur/batterie) : compromis acceptable si vous en connaissez le risque (une coupure " +
                "malgré tout peut corrompre des données). Le gain reste un petit débit d'écriture." + Guidance);
        }

        return new WriteCachingAdvice(WriteCachingVerdict.FlushingDisabledRiskyReenable, true,
            "Vidage du cache d'écriture désactivé SANS alimentation de secours : réactivez-le. Le minuscule " +
            "gain de débit d'écriture ne vaut pas le risque de corruption de données en cas de coupure de " +
            "courant, et il n'apporte rien au jeu." + Guidance);
    }
}
