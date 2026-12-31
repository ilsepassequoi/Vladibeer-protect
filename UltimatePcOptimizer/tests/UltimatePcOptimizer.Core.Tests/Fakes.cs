using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Tests;

/// <summary>
/// An in-memory inventory provider so the whole engine is testable without Windows
/// (spec fiche 09: interfaces isolent les sources pour tester sans machine physique).
/// </summary>
public sealed class FakeInventoryProvider : ISystemInventoryProvider
{
    private readonly HardwareInventory _inventory;
    public FakeInventoryProvider(HardwareInventory inventory) => _inventory = inventory;
    public Task<HardwareInventory> CollectAsync(IProgress<string>? progress = null, CancellationToken ct = default)
        => Task.FromResult(_inventory);
}

/// <summary>Deterministic network probe for testing the diagnostic logic without a network.</summary>
public sealed class FakeNetworkProbe : INetworkProbe
{
    private readonly Dictionary<string, PingResult> _pings;
    private readonly Dictionary<string, DnsResult> _dns;

    public FakeNetworkProbe(
        IEnumerable<PingResult>? pings = null,
        IEnumerable<DnsResult>? dns = null)
    {
        _pings = (pings ?? Enumerable.Empty<PingResult>()).ToDictionary(p => p.Host);
        _dns = (dns ?? Enumerable.Empty<DnsResult>()).ToDictionary(d => d.Host);
    }

    public Task<PingResult> PingAsync(string host, int count, int timeoutMs, CancellationToken ct = default)
        => Task.FromResult(_pings.TryGetValue(host, out var p)
            ? p
            : new PingResult(host, count, count, Enumerable.Repeat(20.0, count).ToList()));

    public Task<DnsResult> ResolveAsync(string host, CancellationToken ct = default)
        => Task.FromResult(_dns.TryGetValue(host, out var d) ? d : new DnsResult(host, true, 10, 1));
}

internal static class Build
{
    private static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;

    public static SourcedValue<T> Val<T>(T v) => SourcedValue<T>.From(v, "test", At, DataReliability.Measured);
    public static SourcedValue<T> Missing<T>() => SourcedValue<T>.Missing("test", At);

    public static HardwareInventory Inventory(
        MemoryInfo? memory = null,
        IReadOnlyList<DisplayInfo>? displays = null,
        IReadOnlyList<GpuInfo>? gpus = null,
        IReadOnlyList<StorageDevice>? storage = null,
        IReadOnlyList<StartupEntry>? startup = null,
        IDictionary<string, string?>? tuning = null)
        => new()
        {
            Memory = memory ?? new MemoryInfo
            {
                TotalBytes = Val(16L * 1024 * 1024 * 1024),
                AvailableBytes = Val(8L * 1024 * 1024 * 1024),
                CommittedBytes = Missing<long>(),
                ConfiguredSpeedMts = Missing<int>(),
                ModuleCount = Val(2),
            },
            Displays = displays ?? Array.Empty<DisplayInfo>(),
            Gpus = gpus ?? Array.Empty<GpuInfo>(),
            Storage = storage ?? Array.Empty<StorageDevice>(),
            StartupItems = startup ?? Array.Empty<StartupEntry>(),
            Tuning = tuning is null ? TuningSnapshot.Empty : new TuningSnapshot(new Dictionary<string, string?>(tuning)),
        };
}
