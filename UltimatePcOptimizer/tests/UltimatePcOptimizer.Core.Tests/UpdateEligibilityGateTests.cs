using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class UpdateEligibilityGateTests
{
    private static UpdateEligibility Eval(CpuArch pkg, CpuArch machine, int minBuild = 0, int osBuild = 26100)
        => UpdateEligibilityGate.Evaluate(new MachineTarget(machine, osBuild), new PackageRequirements(pkg, minBuild));

    [Theory]
    [InlineData(CpuArch.X64)]
    [InlineData(CpuArch.Arm64)]
    [InlineData(CpuArch.X86)]
    public void Exact_architecture_match_is_eligible_without_emulation(CpuArch arch)
    {
        var e = Eval(arch, arch);
        Assert.True(e.Eligible);
        Assert.False(e.RunsEmulated);
        Assert.Empty(e.Problems);
    }

    [Theory]
    [InlineData(CpuArch.X86, CpuArch.X64)]     // WOW64
    [InlineData(CpuArch.X86, CpuArch.Arm64)]   // émulation
    [InlineData(CpuArch.X64, CpuArch.Arm64)]   // émulation x64 sur Windows 11 on Arm
    public void Emulatable_combinations_are_eligible_but_flagged_emulated(CpuArch pkg, CpuArch machine)
    {
        var e = Eval(pkg, machine);
        Assert.True(e.Eligible);
        Assert.True(e.RunsEmulated);
    }

    [Theory]
    [InlineData(CpuArch.Arm64, CpuArch.X64)]   // pas d'émulation ARM sur x64
    [InlineData(CpuArch.X64, CpuArch.X86)]     // 64 bits sur OS 32 bits
    [InlineData(CpuArch.Arm64, CpuArch.X86)]
    public void Incompatible_architectures_are_rejected(CpuArch pkg, CpuArch machine)
    {
        var e = Eval(pkg, machine);
        Assert.False(e.Eligible);
        Assert.Contains(UpdateEligibilityProblem.ArchitectureIncompatible, e.Problems);
    }

    [Fact]
    public void Os_build_below_minimum_is_rejected()
    {
        var e = Eval(CpuArch.X64, CpuArch.X64, minBuild: 26100, osBuild: 22631);
        Assert.False(e.Eligible);
        Assert.Contains(UpdateEligibilityProblem.OsBuildTooOld, e.Problems);
    }

    [Fact]
    public void No_os_requirement_when_minimum_is_zero()
    {
        var e = Eval(CpuArch.X64, CpuArch.X64, minBuild: 0, osBuild: 1);
        Assert.True(e.Eligible);
    }

    [Fact]
    public void Os_build_at_minimum_is_eligible()
    {
        var e = Eval(CpuArch.X64, CpuArch.X64, minBuild: 26100, osBuild: 26100);
        Assert.True(e.Eligible);
    }

    [Fact]
    public void Unknown_architecture_is_rejected_rather_than_assumed()
    {
        var e = Eval(CpuArch.Unknown, CpuArch.X64);
        Assert.False(e.Eligible);
        Assert.Contains(UpdateEligibilityProblem.UnknownArchitecture, e.Problems);
    }

    [Fact]
    public void Multiple_problems_are_all_reported()
    {
        var e = Eval(CpuArch.Arm64, CpuArch.X64, minBuild: 26100, osBuild: 19045);
        Assert.False(e.Eligible);
        Assert.Contains(UpdateEligibilityProblem.ArchitectureIncompatible, e.Problems);
        Assert.Contains(UpdateEligibilityProblem.OsBuildTooOld, e.Problems);
    }

    [Fact]
    public void Summary_is_never_empty()
    {
        Assert.False(string.IsNullOrWhiteSpace(Eval(CpuArch.X64, CpuArch.X64).Summary));
        Assert.False(string.IsNullOrWhiteSpace(Eval(CpuArch.Arm64, CpuArch.X64).Summary));
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => UpdateEligibilityGate.Evaluate(null!, new PackageRequirements(CpuArch.X64, 0)));
        Assert.Throws<ArgumentNullException>(() => UpdateEligibilityGate.Evaluate(new MachineTarget(CpuArch.X64, 1), null!));
    }

    [Theory]
    [InlineData("AMD64", CpuArch.X64)]
    [InlineData("x86_64", CpuArch.X64)]
    [InlineData("x64", CpuArch.X64)]
    [InlineData("ARM64", CpuArch.Arm64)]
    [InlineData("aarch64", CpuArch.Arm64)]
    [InlineData("x86", CpuArch.X86)]
    [InlineData("i686", CpuArch.X86)]
    [InlineData("", CpuArch.Unknown)]
    [InlineData("bidule", CpuArch.Unknown)]
    public void CpuArchParser_normalizes_common_strings(string input, CpuArch expected)
        => Assert.Equal(expected, CpuArchParser.Parse(input));

    [Fact]
    public void CpuArchParser_handles_null()
        => Assert.Equal(CpuArch.Unknown, CpuArchParser.Parse(null));
}
