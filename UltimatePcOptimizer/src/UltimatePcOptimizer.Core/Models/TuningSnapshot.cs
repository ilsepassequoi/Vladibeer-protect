namespace UltimatePcOptimizer.Core.Models;

/// <summary>
/// Stable identifiers for the Windows settings the rule pack reads and (optionally)
/// changes. Keeping them here lets a rule be conditional on the CURRENT value
/// instead of proposing blindly (spec fiche 12: a rule may not apply a change if its
/// conditions are not verified).
/// </summary>
public static class TuningKeys
{
    public const string GameMode = "win.game_mode";          // HKCU GameBar\AutoGameModeEnabled
    public const string Hags = "win.hags";                   // HKLM GraphicsDrivers\HwSchMode
    public const string VisualFx = "win.visualfx";           // HKCU VisualEffects\VisualFXSetting
    public const string ActivePowerPlan = "win.power_plan";  // active scheme GUID
    public const string BackgroundApps = "win.background_apps"; // HKCU BackgroundAccessApplications\GlobalUserDisabled
    public const string AdvertisingId = "win.advertising_id";    // HKCU AdvertisingInfo\Enabled
    public const string AppLaunchTracking = "win.app_launch_tracking"; // HKCU Explorer\Advanced\Start_TrackProgs
    public const string GameDvr = "win.game_dvr";                // HKCU GameConfigStore\GameDVR_Enabled ("1"=actif, "0"=désactivé)
    public const string TrimDisabled = "win.trim_disabled";      // fsutil DisableDeleteNotify (NTFS): "0"=TRIM actif, "1"=désactivé

    // Concrete registry/power targets used by executors.
    public const string GameModeTarget = @"HKCU\Software\Microsoft\GameBar\AutoGameModeEnabled";
    public const string HagsTarget = @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode";
    public const string VisualFxTarget = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects\VisualFXSetting";
    public const string BackgroundAppsTarget = @"HKCU\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications\GlobalUserDisabled";
    public const string AdvertisingIdTarget = @"HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo\Enabled";
    public const string AppLaunchTrackingTarget = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Start_TrackProgs";
    public const string GameDvrTarget = @"HKCU\System\GameConfigStore\GameDVR_Enabled";

    /// <summary>Windows "High performance" power scheme GUID (stable, built-in).</summary>
    public const string HighPerformancePlanGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    /// <summary>Windows "Balanced" power scheme GUID (stable, built-in).</summary>
    public const string BalancedPlanGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";
}

/// <summary>
/// Current value of each known tuning setting (null = not readable). Produced by the
/// read-only audit so rules can compare current vs desired. Not personal data.
/// </summary>
public sealed record TuningSnapshot(IReadOnlyDictionary<string, string?> Settings)
{
    public static TuningSnapshot Empty { get; } = new(new Dictionary<string, string?>());

    public string? Get(string key) => Settings.TryGetValue(key, out var v) ? v : null;
    public bool Has(string key) => Settings.ContainsKey(key) && Settings[key] is not null;
}
