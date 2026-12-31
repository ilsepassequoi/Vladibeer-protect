using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CleanupPathSafetyTests
{
    private static readonly string[] TempRoot = { @"C:\Users\K\AppData\Local\Temp" };

    private static CleanupPathDecision Eval(string path, params string[] roots)
        => CleanupPathSafety.Evaluate(path, roots.Length == 0 ? TempRoot : roots);

    [Fact]
    public void A_file_inside_the_root_is_safe()
    {
        var d = Eval(@"C:\Users\K\AppData\Local\Temp\abc\x.tmp");
        Assert.Equal(CleanupPathVerdict.SafeToDelete, d.Verdict);
        Assert.Equal(TempRoot[0], d.MatchedRoot);
    }

    [Fact]
    public void The_root_itself_is_never_deleted()
    {
        var d = Eval(@"C:\Users\K\AppData\Local\Temp");
        Assert.Equal(CleanupPathVerdict.IsAProtectedRoot, d.Verdict);
    }

    [Fact]
    public void A_path_outside_the_root_is_refused()
    {
        var d = Eval(@"C:\Windows\System32\drivers\etc\hosts");
        Assert.Equal(CleanupPathVerdict.OutsideAllowedRoots, d.Verdict);
    }

    [Fact]
    public void Traversal_that_stays_inside_the_root_is_safe()
    {
        var d = Eval(@"C:\Users\K\AppData\Local\Temp\a\..\b\x.tmp");
        Assert.Equal(CleanupPathVerdict.SafeToDelete, d.Verdict);
    }

    [Fact]
    public void Traversal_that_leaves_the_root_is_refused_as_outside()
    {
        var d = Eval(@"C:\Users\K\AppData\Local\Temp\..\..\..\Windows\x");
        Assert.Equal(CleanupPathVerdict.OutsideAllowedRoots, d.Verdict);
    }

    [Fact]
    public void Traversal_above_the_drive_is_flagged()
    {
        var d = Eval(@"C:\..\..\x", @"C:\Temp");
        Assert.Equal(CleanupPathVerdict.EscapesViaTraversal, d.Verdict);
    }

    [Fact]
    public void Forward_and_back_slashes_are_equivalent()
    {
        var d = CleanupPathSafety.Evaluate("C:/Users/K/AppData/Local/Temp/x", TempRoot);
        Assert.Equal(CleanupPathVerdict.SafeToDelete, d.Verdict);
    }

    [Fact]
    public void Comparison_is_case_insensitive()
    {
        var d = Eval(@"c:\users\k\appdata\local\TEMP\X.TMP");
        Assert.Equal(CleanupPathVerdict.SafeToDelete, d.Verdict);
    }

    [Fact]
    public void A_different_drive_is_outside()
    {
        var d = Eval(@"D:\Users\K\AppData\Local\Temp\x");
        Assert.Equal(CleanupPathVerdict.OutsideAllowedRoots, d.Verdict);
    }

    [Fact]
    public void A_sibling_sharing_a_name_prefix_is_not_inside()
    {
        // "...\Temp2" ne doit pas être considéré comme à l'intérieur de "...\Temp".
        var d = Eval(@"C:\Users\K\AppData\Local\Temp2\x");
        Assert.Equal(CleanupPathVerdict.OutsideAllowedRoots, d.Verdict);
    }

    [Fact]
    public void A_relative_path_is_refused()
    {
        var d = Eval(@"Temp\x.tmp");
        Assert.Equal(CleanupPathVerdict.NotAbsolute, d.Verdict);
    }

    [Fact]
    public void A_unc_path_is_refused()
    {
        var d = Eval(@"\\server\share\x");
        Assert.Equal(CleanupPathVerdict.NotAbsolute, d.Verdict);
    }

    [Fact]
    public void No_allowed_roots_means_nothing_is_safe()
    {
        var d = CleanupPathSafety.Evaluate(@"C:\Temp\x", Array.Empty<string>());
        Assert.Equal(CleanupPathVerdict.OutsideAllowedRoots, d.Verdict);
    }

    [Fact]
    public void Picks_the_matching_root_among_several()
    {
        var d = CleanupPathSafety.Evaluate(@"C:\Windows\Temp\x",
            new[] { @"C:\Users\K\AppData\Local\Temp", @"C:\Windows\Temp" });
        Assert.Equal(CleanupPathVerdict.SafeToDelete, d.Verdict);
        Assert.Equal(@"C:\Windows\Temp", d.MatchedRoot);
    }

    [Fact]
    public void A_non_absolute_allowed_root_throws()
        => Assert.Throws<ArgumentException>(() => CleanupPathSafety.Evaluate(@"C:\Temp\x", new[] { @"Temp" }));

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => CleanupPathSafety.Evaluate(null!, TempRoot));
        Assert.Throws<ArgumentNullException>(() => CleanupPathSafety.Evaluate(@"C:\Temp\x", null!));
    }
}
