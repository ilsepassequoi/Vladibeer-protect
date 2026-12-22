using System.Runtime.Versioning;
using Microsoft.Win32;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.SystemInsight.Windows.Collectors;

/// <summary>
/// Installed software and startup items from documented registry locations
/// (spec fiche 24 / 31). Read-only. Classifies games/streaming/security heuristically
/// but never concludes "malware" from a name alone (fiche 24).
/// </summary>
[SupportedOSPlatform("windows")]
internal static class SoftwareCollector
{
    private static readonly (RegistryHive Hive, string Path)[] UninstallKeys =
    {
        (RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
        (RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
        (RegistryHive.CurrentUser,  @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
    };

    public static IReadOnlyList<SoftwareEntry> Collect(DateTimeOffset at, List<string> notes)
    {
        var seen = new Dictionary<string, SoftwareEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var (hive, path) in UninstallKeys)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
                using var key = baseKey.OpenSubKey(path);
                if (key is null) continue;
                foreach (var subName in key.GetSubKeyNames())
                {
                    using var sub = key.OpenSubKey(subName);
                    var name = sub?.GetValue("DisplayName")?.ToString();
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    if (sub!.GetValue("SystemComponent") is int sc && sc == 1) continue;

                    var entry = new SoftwareEntry(
                        name!,
                        sub.GetValue("Publisher")?.ToString(),
                        sub.GetValue("DisplayVersion")?.ToString(),
                        sub.GetValue("InstallLocation")?.ToString(),
                        ParseInstallDate(sub.GetValue("InstallDate")?.ToString()),
                        Classify(name!, sub.GetValue("Publisher")?.ToString()));
                    seen[name!] = entry;
                }
            }
            catch { notes.Add($"Logiciels : lecture de {path} impossible."); }
        }

        return seen.Values.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static IReadOnlyList<StartupEntry> CollectStartup(DateTimeOffset at, List<string> notes)
    {
        var list = new List<StartupEntry>();
        (RegistryHive Hive, string Path, string Label)[] runKeys =
        {
            (RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "HKLM\\Run"),
            (RegistryHive.CurrentUser,  @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "HKCU\\Run"),
        };

        foreach (var (hive, path, label) in runKeys)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
                using var key = baseKey.OpenSubKey(path);
                if (key is null) continue;
                foreach (var valueName in key.GetValueNames())
                    list.Add(new StartupEntry(valueName, key.GetValue(valueName)?.ToString(), label, true));
            }
            catch { notes.Add($"Démarrage : lecture de {label} impossible."); }
        }

        try
        {
            var startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            if (Directory.Exists(startupFolder))
                foreach (var file in Directory.EnumerateFiles(startupFolder))
                    list.Add(new StartupEntry(Path.GetFileNameWithoutExtension(file), file, "Dossier Démarrage", true));
        }
        catch { notes.Add("Démarrage : lecture du dossier de démarrage impossible."); }

        return list;
    }

    private static SoftwareCategory Classify(string name, string? publisher)
    {
        string n = name.ToLowerInvariant(), p = (publisher ?? "").ToLowerInvariant();
        if (n.Contains("obs") || n.Contains("streamlabs") || n.Contains("xsplit")) return SoftwareCategory.Streaming;
        if (n.Contains("fortnite") || n.Contains("valorant") || n.Contains("steam") || n.Contains("epic games") || n.Contains("riot")) return SoftwareCategory.Game;
        if (n.Contains("nvidia") || n.Contains("geforce") || n.Contains("radeon") || n.Contains("realtek") || n.Contains("driver")) return SoftwareCategory.Driver;
        if (n.Contains("defender") || n.Contains("antivirus") || n.Contains("malwarebytes") || p.Contains("eset") || p.Contains("kaspersky")) return SoftwareCategory.Security;
        if (p.Contains("microsoft")) return SoftwareCategory.System;
        return SoftwareCategory.Unknown;
    }

    private static DateTimeOffset? ParseInstallDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Length != 8) return null;
        return DateTimeOffset.TryParseExact(raw, "yyyyMMdd", null,
            System.Globalization.DateTimeStyles.AssumeLocal, out var dt) ? dt : null;
    }
}
