using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Grades bufferbloat from the latency increase under load (spec fiche 85). Thresholds
/// follow the common convention used by public bufferbloat tests (increase in ms over
/// the idle baseline). Pure and documented, so results are reproducible.
/// </summary>
public static class BufferbloatGrader
{
    // Latency-increase thresholds in ms.
    public const double GradeAUnder = 30;
    public const double GradeBUnder = 60;
    public const double GradeCUnder = 100;
    public const double GradeDUnder = 200;

    public static BufferbloatResult Grade(double idleMs, double loadedMs)
    {
        var increase = Math.Max(0, loadedMs - idleMs);
        var grade = increase < GradeAUnder ? BufferbloatGrade.A
                  : increase < GradeBUnder ? BufferbloatGrade.B
                  : increase < GradeCUnder ? BufferbloatGrade.C
                  : increase < GradeDUnder ? BufferbloatGrade.D
                  : BufferbloatGrade.F;
        return new BufferbloatResult(Math.Round(idleMs, 1), Math.Round(loadedMs, 1), Math.Round(increase, 1), grade);
    }
}
