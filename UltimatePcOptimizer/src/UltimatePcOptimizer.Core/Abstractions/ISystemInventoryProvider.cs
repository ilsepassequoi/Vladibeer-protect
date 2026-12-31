using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Abstractions;

/// <summary>
/// Supplies a read-only hardware/software inventory. The real implementation
/// (SystemInsight.Windows) uses WMI/CIM, documented registry reads and Windows
/// APIs. Tests use a fake. This boundary lets the whole engine be tested without
/// a physical Windows machine (spec fiche 09).
/// </summary>
public interface ISystemInventoryProvider
{
    /// <summary>
    /// Collects the inventory without modifying anything (spec fiche 18).
    /// Must populate <see cref="HardwareInventory.CollectionNotes"/> for every
    /// datum it could not obtain, rather than inventing a value.
    /// </summary>
    Task<HardwareInventory> CollectAsync(IProgress<string>? progress = null, CancellationToken ct = default);
}
