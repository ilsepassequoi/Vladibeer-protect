using System.Runtime.Versioning;
using Microsoft.Win32;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.SystemInsight.Windows.Collectors;

namespace UltimatePcOptimizer.SystemInsight.Windows;

/// <summary>
/// Real read-only inventory for Windows 11 (spec fiche 18–27). Every value is
/// tagged with the source that produced it; anything that cannot be read is added
/// to <see cref="HardwareInventory.CollectionNotes"/> rather than guessed
/// (fiche 18: indiquer les éléments non détectés).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsInventoryProvider : ISystemInventoryProvider
{
    public Task<HardwareInventory> CollectAsync(IProgress<string>? progress = null, CancellationToken ct = default)
        => Task.Run(() => Collect(progress, ct), ct);

    private static HardwareInventory Collect(IProgress<string>? progress, CancellationToken ct)
    {
        var at = DateTimeOffset.UtcNow;
        var notes = new List<string>();

        progress?.Report("Windows…");
        var windows = CollectWindows(at, notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Processeur…");
        var cpu = CollectCpu(at, notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Carte(s) graphique(s)…");
        var gpus = CollectGpus(at, notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Mémoire…");
        var memory = CollectMemory(at, notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Stockage…");
        var storage = CollectStorage(at, notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Écrans…");
        var displays = DisplayCollector.Collect(at, notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Carte mère / BIOS…");
        var board = CollectMotherboard(at, notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Logiciels installés…");
        var software = SoftwareCollector.Collect(at, notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Éléments de démarrage…");
        var startup = SoftwareCollector.CollectStartup(at, notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Services Windows…");
        var services = ProcessServiceCollector.CollectServices(notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Processus (échantillon CPU)…");
        var processes = ProcessServiceCollector.CollectTopProcesses(15, notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Réglages Windows actuels…");
        var tuning = TuningCollector.Collect(notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Jeux installés…");
        var gameExes = GameCollector.DiscoverExecutables(notes);
        var games = Core.Diagnostics.GameMatcher.Match(software, gameExes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Analyse des fichiers temporaires…");
        var cleanup = CleanupCollector.Scan(notes);
        ct.ThrowIfCancellationRequested();

        progress?.Report("Logiciels de streaming…");
        var streaming = CollectStreaming(software);

        return new HardwareInventory
        {
            CapturedAt = at,
            Windows = windows,
            Cpu = cpu,
            Gpus = gpus,
            Memory = memory,
            Storage = storage,
            Displays = displays,
            Motherboard = board,
            InstalledSoftware = software,
            StartupItems = startup,
            Services = services,
            TopProcesses = processes,
            Tuning = tuning,
            DetectedGames = games,
            Cleanup = cleanup,
            StreamingTools = streaming,
            CollectionNotes = notes
        };
    }

    private static WindowsInfo CollectWindows(DateTimeOffset at, List<string> notes)
    {
        const string src = @"registry:HKLM\...\CurrentVersion";
        string? edition = null, displayVersion = null, arch = null; int build = 0;
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            edition = key?.GetValue("ProductName")?.ToString();
            displayVersion = key?.GetValue("DisplayVersion")?.ToString();
            int.TryParse(key?.GetValue("CurrentBuildNumber")?.ToString(), out build);
        }
        catch { notes.Add("Windows : lecture du registre CurrentVersion impossible."); }

        arch = Environment.Is64BitOperatingSystem ? "x64" : "x86";
        bool elevated = IsElevated();

        return new WindowsInfo
        {
            Edition = Opt(edition, src, at),
            DisplayVersion = Opt(displayVersion, src, at),
            Build = build > 0 ? SourcedValue<int>.From(build, src, at) : SourcedValue<int>.Missing(src, at),
            Architecture = SourcedValue<string>.From(arch, "Environment", at),
            IsElevated = SourcedValue<bool>.From(elevated, "WindowsIdentity", at, DataReliability.Measured),
        };
    }

    private static CpuInfo CollectCpu(DateTimeOffset at, List<string> notes)
    {
        const string src = "WMI:Win32_Processor";
        var mo = Wmi.Query("SELECT * FROM Win32_Processor").FirstOrDefault();
        if (mo is null)
        {
            notes.Add("CPU : Win32_Processor indisponible.");
            return new CpuInfo
            {
                Manufacturer = SourcedValue<string>.Missing(src, at),
                Model = SourcedValue<string>.Missing(src, at),
                PhysicalCores = SourcedValue<int>.Missing(src, at),
                LogicalCores = SourcedValue<int>.From(Environment.ProcessorCount, "Environment", at),
                BaseClockMhz = SourcedValue<int>.Missing(src, at),
                ObservedClockMhz = SourcedValue<int>.Missing(src, at),
                TotalUsagePercent = SourcedValue<double>.Missing(src, at),
                Throttling = SourcedValue<bool>.Missing(src, at),
            };
        }

        var cur = Wmi.Int(mo, "CurrentClockSpeed");
        var max = Wmi.Int(mo, "MaxClockSpeed");
        var load = Wmi.Int(mo, "LoadPercentage");
        return new CpuInfo
        {
            Manufacturer = Opt(Wmi.Str(mo, "Manufacturer"), src, at),
            Model = Opt(Wmi.Str(mo, "Name"), src, at),
            PhysicalCores = OptInt(Wmi.Int(mo, "NumberOfCores"), src, at),
            LogicalCores = OptInt(Wmi.Int(mo, "NumberOfLogicalProcessors"), src, at),
            // MaxClockSpeed is the declared base, NOT a guaranteed boost (fiche 19).
            BaseClockMhz = OptInt(max, src, at),
            ObservedClockMhz = cur.HasValue
                ? SourcedValue<int>.From(cur.Value, src, at, DataReliability.Measured)
                : SourcedValue<int>.Missing(src, at),
            TotalUsagePercent = load.HasValue
                ? SourcedValue<double>.From(load.Value, src, at, DataReliability.Measured)
                : SourcedValue<double>.Missing(src, at),
            Throttling = SourcedValue<bool>.Missing("capteur additionnel requis", at),
        };
    }

    private static IReadOnlyList<GpuInfo> CollectGpus(DateTimeOffset at, List<string> notes)
    {
        const string src = "WMI:Win32_VideoController";
        var list = new List<GpuInfo>();
        foreach (var mo in Wmi.Query("SELECT * FROM Win32_VideoController"))
        {
            var name = Wmi.Str(mo, "Name");
            var vendor = Wmi.Str(mo, "AdapterCompatibility");
            var adapterRam = Wmi.Long(mo, "AdapterRAM"); // note: capped at 4 GiB for old WMI
            list.Add(new GpuInfo
            {
                Manufacturer = Opt(vendor, src, at),
                Model = Opt(name, src, at),
                VideoMemoryBytes = adapterRam.HasValue && adapterRam.Value > 0
                    ? SourcedValue<long>.From(adapterRam.Value, src, at, DataReliability.LowConfidence)
                    : SourcedValue<long>.Missing(src + " (VRAM non fiable via WMI)", at),
                DriverVersion = Opt(Wmi.Str(mo, "DriverVersion"), src, at),
                DriverDate = Wmi.WmiDate(Wmi.Str(mo, "DriverDate")) is { } d
                    ? SourcedValue<DateTimeOffset>.From(d, src, at)
                    : SourcedValue<DateTimeOffset>.Missing(src, at),
                IsIntegrated = (name ?? "").Contains("Intel", StringComparison.OrdinalIgnoreCase)
                               || (name ?? "").Contains("AMD Radeon(TM) Graphics", StringComparison.OrdinalIgnoreCase),
            });
        }
        if (list.Count == 0) notes.Add("GPU : Win32_VideoController n'a retourné aucun adaptateur.");
        return list;
    }

    private static MemoryInfo CollectMemory(DateTimeOffset at, List<string> notes)
    {
        const string os = "WMI:Win32_OperatingSystem";
        long total = 0, avail = 0; int speed = 0, modules = 0;

        var osMo = Wmi.Query("SELECT TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem").FirstOrDefault();
        if (osMo is not null)
        {
            total = (Wmi.Long(osMo, "TotalVisibleMemorySize") ?? 0) * 1024;      // KiB -> bytes
            avail = (Wmi.Long(osMo, "FreePhysicalMemory") ?? 0) * 1024;
        }
        else notes.Add("Mémoire : Win32_OperatingSystem indisponible.");

        var csMo = Wmi.Query("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem").FirstOrDefault();
        if (csMo is not null && total == 0)
            total = Wmi.Long(csMo, "TotalPhysicalMemory") ?? 0;

        foreach (var dimm in Wmi.Query("SELECT Speed FROM Win32_PhysicalMemory"))
        {
            modules++;
            speed = Math.Max(speed, Wmi.Int(dimm, "Speed") ?? 0);
        }

        return new MemoryInfo
        {
            TotalBytes = total > 0 ? SourcedValue<long>.From(total, os, at, DataReliability.Measured) : SourcedValue<long>.Missing(os, at),
            AvailableBytes = avail > 0 ? SourcedValue<long>.From(avail, os, at, DataReliability.Measured) : SourcedValue<long>.Missing(os, at),
            CommittedBytes = SourcedValue<long>.Missing("compteur de performance requis", at),
            ConfiguredSpeedMts = speed > 0
                ? SourcedValue<int>.From(speed, "WMI:Win32_PhysicalMemory", at, DataReliability.LowConfidence)
                : SourcedValue<int>.Missing("WMI:Win32_PhysicalMemory (SMBIOS parfois incomplet)", at),
            ModuleCount = modules > 0 ? SourcedValue<int>.From(modules, "WMI:Win32_PhysicalMemory", at) : SourcedValue<int>.Missing("WMI:Win32_PhysicalMemory", at),
        };
    }

    private static IReadOnlyList<StorageDevice> CollectStorage(DateTimeOffset at, List<string> notes)
    {
        const string src = "WMI:Win32_DiskDrive";
        var list = new List<StorageDevice>();
        foreach (var mo in Wmi.Query("SELECT Model, Size, MediaType, Status FROM Win32_DiskDrive"))
        {
            list.Add(new StorageDevice
            {
                Model = Opt(Wmi.Str(mo, "Model"), src, at),
                CapacityBytes = OptLong(Wmi.Long(mo, "Size"), src, at),
                MediaType = Opt(Wmi.Str(mo, "MediaType"), src, at),
                // Status is WMI's coarse health; detailed SMART needs MSStorageDriver (fiche 46).
                SmartStatus = Opt(Wmi.Str(mo, "Status"), src, at),
                TrimEnabled = SourcedValue<bool>.Missing("fsutil behavior query DisableDeleteNotify requis", at),
            });
        }
        if (list.Count == 0) notes.Add("Stockage : Win32_DiskDrive n'a retourné aucun disque.");
        return list;
    }

    private static MotherboardInfo CollectMotherboard(DateTimeOffset at, List<string> notes)
    {
        const string board = "WMI:Win32_BaseBoard";
        const string bios = "WMI:Win32_BIOS";
        var b = Wmi.Query("SELECT Manufacturer, Product FROM Win32_BaseBoard").FirstOrDefault();
        var bi = Wmi.Query("SELECT SMBIOSBIOSVersion FROM Win32_BIOS").FirstOrDefault();

        bool? secureBoot = null, tpm = null;
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State");
            if (k?.GetValue("UEFISecureBootEnabled") is int v) secureBoot = v == 1;
        }
        catch { /* leave unavailable */ }

        var tpmMo = Wmi.Query("SELECT IsEnabled_InitialValue FROM Win32_Tpm", "root\\CIMV2\\Security\\MicrosoftTpm").FirstOrDefault();
        if (tpmMo is not null) tpm = true;

        return new MotherboardInfo
        {
            Manufacturer = Opt(b is null ? null : Wmi.Str(b, "Manufacturer"), board, at),
            Model = Opt(b is null ? null : Wmi.Str(b, "Product"), board, at),
            BiosVersion = Opt(bi is null ? null : Wmi.Str(bi, "SMBIOSBIOSVersion"), bios, at),
            SecureBoot = secureBoot.HasValue ? SourcedValue<bool>.From(secureBoot.Value, "registry:SecureBoot\\State", at) : SourcedValue<bool>.Missing("registry:SecureBoot\\State", at),
            Tpm2 = tpm.HasValue ? SourcedValue<bool>.From(tpm.Value, "WMI:Win32_Tpm", at) : SourcedValue<bool>.Missing("WMI:Win32_Tpm", at),
        };
    }

    private static IReadOnlyList<Core.Models.StreamingToolInfo> CollectStreaming(
        IReadOnlyList<Core.Models.SoftwareEntry> software)
    {
        var withConfig = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (Directory.Exists(Path.Combine(appData, "obs-studio"))) withConfig.Add("obs");
        }
        catch { /* config presence is best-effort */ }

        return Core.Diagnostics.StreamingMatcher.Match(software, withConfig);
    }

    private static bool IsElevated()
    {
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }

    private static SourcedValue<string> Opt(string? v, string src, DateTimeOffset at) =>
        string.IsNullOrWhiteSpace(v) ? SourcedValue<string>.Missing(src, at) : SourcedValue<string>.From(v!, src, at);
    private static SourcedValue<int> OptInt(int? v, string src, DateTimeOffset at) =>
        v.HasValue ? SourcedValue<int>.From(v.Value, src, at) : SourcedValue<int>.Missing(src, at);
    private static SourcedValue<long> OptLong(long? v, string src, DateTimeOffset at) =>
        v.HasValue ? SourcedValue<long>.From(v.Value, src, at) : SourcedValue<long>.Missing(src, at);
}
