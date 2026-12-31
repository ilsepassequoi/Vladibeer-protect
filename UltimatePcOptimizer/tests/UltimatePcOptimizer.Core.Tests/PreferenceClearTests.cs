using UltimatePcOptimizer.Core.Preferences;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PreferenceClearTests
{
    [Fact]
    public async Task ClearAll_removes_every_exclusion()
    {
        var dir = Path.Combine(Path.GetTempPath(), "upo-prefclear-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new JsonPreferenceStore(dir);
            await store.SetExcludedAsync("A", true);
            await store.SetExcludedAsync("B", true);
            Assert.Equal(2, (await store.GetExcludedRuleIdsAsync()).Count);

            await store.ClearAllExclusionsAsync();
            Assert.Empty(await store.GetExcludedRuleIdsAsync());

            // Persisted empty across instances.
            Assert.Empty(await new JsonPreferenceStore(dir).GetExcludedRuleIdsAsync());
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task ClearAll_on_empty_is_safe()
    {
        var dir = Path.Combine(Path.GetTempPath(), "upo-prefclear-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new JsonPreferenceStore(dir);
            await store.ClearAllExclusionsAsync();
            Assert.Empty(await store.GetExcludedRuleIdsAsync());
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
