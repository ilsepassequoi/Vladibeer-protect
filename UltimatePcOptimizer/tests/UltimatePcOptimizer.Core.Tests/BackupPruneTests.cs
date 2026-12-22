using UltimatePcOptimizer.Core.Backup;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class BackupPruneTests
{
    private static async Task<JsonBackupStore> Seed(string dir, int count)
    {
        var store = new JsonBackupStore(dir);
        for (int i = 0; i < count; i++)
        {
            await store.CaptureAsync(new BackupEntry(
                $"HKCU\\K{i}\\V", "RULE", "old", "new",
                DateTimeOffset.UtcNow.AddSeconds(i), Guid.NewGuid()));
        }
        return store;
    }

    [Fact]
    public async Task Prune_keeps_newest_and_deletes_rest()
    {
        var dir = Path.Combine(Path.GetTempPath(), "upo-prune-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = await Seed(dir, 10);
            var deleted = await store.PruneAsync(keepMax: 4);
            Assert.Equal(6, deleted);
            Assert.Equal(4, (await store.ListAsync()).Count);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Prune_is_noop_when_under_limit()
    {
        var dir = Path.Combine(Path.GetTempPath(), "upo-prune-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = await Seed(dir, 3);
            Assert.Equal(0, await store.PruneAsync(keepMax: 10));
            Assert.Equal(3, (await store.ListAsync()).Count);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Prune_zero_removes_all()
    {
        var dir = Path.Combine(Path.GetTempPath(), "upo-prune-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = await Seed(dir, 5);
            Assert.Equal(5, await store.PruneAsync(keepMax: 0));
            Assert.Empty(await store.ListAsync());
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
