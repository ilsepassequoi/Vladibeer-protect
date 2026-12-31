namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Liste BLANCHE, écrite à la main, des sous-arbres du registre que l'application est autorisée à
/// modifier (spec fiches 09/10, moindre privilège). C'est la source de vérité indépendante que
/// <see cref="RegistryWriteTargetPolicy"/> utilise : une écriture n'est permise que si sa cible est
/// égale à, ou descend de, l'une de ces clés. Chaque entrée est une clé précise et étroite (jamais une
/// ruche entière), rattachée à la règle qui l'écrit.
///
/// <para>Un test d'invariant vérifie que CHAQUE cible de registre que le catalogue de règles émet tombe
/// bien dans cette liste : si une future règle vise une clé non prévue, l'invariant casse — c'est
/// voulu, la liste doit être revue en conscience, jamais élargie à l'aveugle.</para>
/// </summary>
public static class SanctionedRegistryKeys
{
    /// <summary>Game Mode — HKCU GameBar (fiche 34, <c>GameModeRule</c>).</summary>
    public const string GameBar = @"HKCU\Software\Microsoft\GameBar";

    /// <summary>Game DVR / capture en arrière-plan — HKCU GameConfigStore (fiche 34, <c>GameDvrRule</c>).</summary>
    public const string GameConfigStore = @"HKCU\System\GameConfigStore";

    /// <summary>Effets visuels — HKCU Explorer\VisualEffects (fiche 36, <c>VisualEffectsRule</c>).</summary>
    public const string VisualEffects = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects";

    /// <summary>Applications en arrière-plan — HKCU BackgroundAccessApplications (fiche 32, <c>BackgroundAppsRule</c>).</summary>
    public const string BackgroundAccessApplications = @"HKCU\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications";

    /// <summary>Identifiant de publicité — HKCU AdvertisingInfo (confidentialité, <c>PrivacyRule</c>).</summary>
    public const string AdvertisingInfo = @"HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo";

    /// <summary>Suivi des lancements d'applications — HKCU Explorer\Advanced (confidentialité, <c>AppLaunchTrackingRule</c>).</summary>
    public const string ExplorerAdvanced = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    /// <summary>Planification matérielle du GPU (HAGS) — HLKM GraphicsDrivers (fiche 35, <c>HagsRule</c>).</summary>
    public const string GraphicsDrivers = @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers";

    /// <summary>Optimisations plein écran par jeu — HKCU AppCompatFlags\Layers (fiche 65/69, <c>GameProfileRule</c>).</summary>
    public const string AppCompatFlagsLayers = @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";

    /// <summary>Toutes les clés sanctionnées.</summary>
    public static IReadOnlyList<string> All { get; } = new[]
    {
        GameBar,
        GameConfigStore,
        VisualEffects,
        BackgroundAccessApplications,
        AdvertisingInfo,
        ExplorerAdvanced,
        GraphicsDrivers,
        AppCompatFlagsLayers,
    };
}
