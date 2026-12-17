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

internal static class Build
{
    private static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;

    public static SourcedValue<T> Val<T>(T v) => SourcedValue<T>.From(v, "test", At, DataReliability.Measured);
    public static SourcedValue<T> Missing<T>() => SourcedValue<T>.Missing("test", At);

    public static HardwareInventory Inventory(
        MemoryInfo? memory = null,
        IReadOnlyList<DisplayInfo>? displays = null,
        IReadOnlyList<GpuInfo>? gpus = null,
        IReadOnlyList<StorageDevice>? storage = null)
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
        };
}
