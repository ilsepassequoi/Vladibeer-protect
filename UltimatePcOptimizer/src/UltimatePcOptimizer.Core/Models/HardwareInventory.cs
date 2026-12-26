namespace UltimatePcOptimizer.Core.Models;

/// <summary>CPU identification and live load (spec fiche 19 / 40).</summary>
public sealed record CpuInfo
{
    public SourcedValue<string> Manufacturer { get; init; } = default!;
    public SourcedValue<string> Model { get; init; } = default!;
    public SourcedValue<int> PhysicalCores { get; init; } = default!;
    public SourcedValue<int> LogicalCores { get; init; } = default!;
    /// <summary>Declared/base clock in MHz. NOT a guaranteed max (fiche 19).</summary>
    public SourcedValue<int> BaseClockMhz { get; init; } = default!;
    /// <summary>Instantaneous observed clock in MHz, if a sensor exposed it.</summary>
    public SourcedValue<int> ObservedClockMhz { get; init; } = default!;
    public SourcedValue<double> TotalUsagePercent { get; init; } = default!;
    /// <summary>True when a thermal/power limit indicator was detected.</summary>
    public SourcedValue<bool> Throttling { get; init; } = default!;
}

/// <summary>A single display adapter (spec fiche 20).</summary>
public sealed record GpuInfo
{
    public SourcedValue<string> Manufacturer { get; init; } = default!;
    public SourcedValue<string> Model { get; init; } = default!;
    public SourcedValue<long> VideoMemoryBytes { get; init; } = default!;
    public SourcedValue<string> DriverVersion { get; init; } = default!;
    public SourcedValue<DateTimeOffset> DriverDate { get; init; } = default!;
    public bool IsNvidia => (Manufacturer.Value ?? "").Contains("NVIDIA", StringComparison.OrdinalIgnoreCase);
    public bool IsIntegrated { get; init; }
}

/// <summary>System memory state (spec fiche 21 / 44).</summary>
public sealed record MemoryInfo
{
    public SourcedValue<long> TotalBytes { get; init; } = default!;
    public SourcedValue<long> AvailableBytes { get; init; } = default!;
    public SourcedValue<long> CommittedBytes { get; init; } = default!;
    /// <summary>Configured DIMM speed in MT/s, if firmware exposed it (may be wrong, fiche 21).</summary>
    public SourcedValue<int> ConfiguredSpeedMts { get; init; } = default!;
    public SourcedValue<int> ModuleCount { get; init; } = default!;
}

public sealed record StorageDevice
{
    public SourcedValue<string> Model { get; init; } = default!;
    public SourcedValue<long> CapacityBytes { get; init; } = default!;
    /// <summary>SSD vs HDD vs NVMe when exposed; otherwise Unknown.</summary>
    public SourcedValue<string> MediaType { get; init; } = default!;
    /// <summary>SMART overall health string when the driver exposes it (fiche 46).</summary>
    public SourcedValue<string> SmartStatus { get; init; } = default!;
    public SourcedValue<bool> TrimEnabled { get; init; } = default!;
}

public sealed record DisplayInfo
{
    public SourcedValue<string> Name { get; init; } = default!;
    public SourcedValue<int> WidthPx { get; init; } = default!;
    public SourcedValue<int> HeightPx { get; init; } = default!;
    /// <summary>The refresh rate the mode is actually running at, in Hz (fiche 23).</summary>
    public SourcedValue<int> ActiveRefreshHz { get; init; } = default!;
    /// <summary>Highest refresh rate the display advertises for the active mode.</summary>
    public SourcedValue<int> MaxSupportedRefreshHz { get; init; } = default!;

    /// <summary>fiche 23: the report must distinguish supported vs really-active refresh.</summary>
    public bool RunningBelowCapability =>
        ActiveRefreshHz.IsAvailable && MaxSupportedRefreshHz.IsAvailable &&
        ActiveRefreshHz.Value < MaxSupportedRefreshHz.Value;
}

public sealed record MotherboardInfo
{
    public SourcedValue<string> Manufacturer { get; init; } = default!;
    public SourcedValue<string> Model { get; init; } = default!;
    public SourcedValue<string> BiosVersion { get; init; } = default!;
    public SourcedValue<bool> SecureBoot { get; init; } = default!;
    public SourcedValue<bool> Tpm2 { get; init; } = default!;
}

public sealed record WindowsInfo
{
    public SourcedValue<string> Edition { get; init; } = default!;
    public SourcedValue<string> DisplayVersion { get; init; } = default!;  // e.g. 23H2
    public SourcedValue<int> Build { get; init; } = default!;
    public SourcedValue<string> Architecture { get; init; } = default!;
    public SourcedValue<bool> IsElevated { get; init; } = default!;
}

/// <summary>
/// The complete read-only snapshot produced by the audit (fiche 18). Each audit
/// gets a unique id and a timestamp so later audits can be compared (fiche 95).
/// </summary>
public sealed record HardwareInventory
{
    public Guid AuditId { get; init; } = Guid.NewGuid();
    public DateTimeOffset CapturedAt { get; init; } = DateTimeOffset.UtcNow;

    public WindowsInfo Windows { get; init; } = new();
    public CpuInfo Cpu { get; init; } = new();
    public IReadOnlyList<GpuInfo> Gpus { get; init; } = Array.Empty<GpuInfo>();
    public MemoryInfo Memory { get; init; } = new();
    public IReadOnlyList<StorageDevice> Storage { get; init; } = Array.Empty<StorageDevice>();
    public IReadOnlyList<DisplayInfo> Displays { get; init; } = Array.Empty<DisplayInfo>();
    public MotherboardInfo Motherboard { get; init; } = new();

    public IReadOnlyList<SoftwareEntry> InstalledSoftware { get; init; } = Array.Empty<SoftwareEntry>();
    public IReadOnlyList<StartupEntry> StartupItems { get; init; } = Array.Empty<StartupEntry>();
    public IReadOnlyList<ServiceEntry> Services { get; init; } = Array.Empty<ServiceEntry>();
    public IReadOnlyList<ProcessSnapshot> TopProcesses { get; init; } = Array.Empty<ProcessSnapshot>();

    /// <summary>Current value of known Windows tuning settings (fiche 12 conditionality).</summary>
    public TuningSnapshot Tuning { get; init; } = TuningSnapshot.Empty;

    /// <summary>Games detected as installed (fiche 63). Read-only identification.</summary>
    public IReadOnlyList<GameInfo> DetectedGames { get; init; } = Array.Empty<GameInfo>();

    /// <summary>Read-only temp-cleanup scan with safe-to-recover sizes (fiche 29).</summary>
    public CleanupScan Cleanup { get; init; } = CleanupScan.Empty;

    /// <summary>Streaming tools detected as installed (fiche 71). Read-only.</summary>
    public IReadOnlyList<StreamingToolInfo> StreamingTools { get; init; } = Array.Empty<StreamingToolInfo>();

    /// <summary>Human-readable notes about what could not be collected and why.</summary>
    public IReadOnlyList<string> CollectionNotes { get; init; } = Array.Empty<string>();
}

public sealed record SoftwareEntry(
    string Name, string? Publisher, string? Version, string? InstallLocation,
    DateTimeOffset? InstallDate, SoftwareCategory Category);

public enum SoftwareCategory { Unknown, Game, Streaming, Peripheral, Security, Driver, System, Utility }

public sealed record StartupEntry(
    string Name, string? Command, string Source /* Registry/StartupFolder/Task */, bool Enabled);

public sealed record ServiceEntry(
    string Name, string DisplayName, string Status, string StartType,
    string? Account, IReadOnlyList<string> DependsOn, ServiceOwner Owner);

public enum ServiceOwner { Microsoft, Driver, Security, ThirdParty, Unknown }

public sealed record ProcessSnapshot(
    int Pid, string Name, string? Publisher, string? Path,
    double CpuPercent, long WorkingSetBytes, TimeSpan Uptime);
