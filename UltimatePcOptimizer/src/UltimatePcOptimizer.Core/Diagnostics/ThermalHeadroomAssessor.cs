namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>How far a component sits from its throttle point (thème refroidissement, section E).</summary>
public enum ThermalHeadroom
{
    /// <summary>More than <see cref="ThermalHeadroomAssessor.WarmMarginC"/> below the throttle point.</summary>
    Cool,

    /// <summary>Within <see cref="ThermalHeadroomAssessor.WarmMarginC"/> of the throttle point.</summary>
    Warm,

    /// <summary>Within <see cref="ThermalHeadroomAssessor.HotMarginC"/> of the throttle point.</summary>
    Hot,

    /// <summary>At or above the throttle point — the component is clocking down.</summary>
    Throttling
}

/// <summary>
/// Pure assessor: given a <b>measured</b> component temperature and its known throttle point,
/// it reports how much thermal headroom remains and classifies it Cool / Warm / Hot /
/// Throttling. The headroom, not the raw number, is what matters — a CPU at 85 °C with a
/// 100 °C limit is fine, a GPU at 85 °C with an 88 °C limit is not.
///
/// <para>The temperature reading itself (a real sensor on the CPU/GPU) lives on the Windows
/// side and is marked 🔲; this class only reasons about the numbers. Any cooling action
/// (dusting, improving airflow, repasting) stays GUIDED — the app never changes a fan curve
/// or a power limit on its own. The wording is honest: a reading depends on ambient
/// temperature, current load and sensor accuracy, so a single value is a snapshot, not a
/// verdict on the hardware. Celsius throughout, exactly as the sensors report it.</para>
/// </summary>
public static class ThermalHeadroomAssessor
{
    /// <summary>At or within this many °C of the throttle point, the component is <see cref="ThermalHeadroom.Hot"/>.</summary>
    public const double HotMarginC = 5.0;

    /// <summary>At or within this many °C of the throttle point (but beyond <see cref="HotMarginC"/>), the component is <see cref="ThermalHeadroom.Warm"/>.</summary>
    public const double WarmMarginC = 15.0;

    /// <summary>
    /// Assesses a measured <paramref name="currentTempC"/> against a component's
    /// <paramref name="throttleTempC"/> (the temperature at which it clocks down).
    /// </summary>
    /// <param name="currentTempC">Measured temperature in °C. Must be a finite number.</param>
    /// <param name="throttleTempC">The component's throttle point in °C. Must be &gt; 0.</param>
    public static ThermalHeadroomResult Assess(double currentTempC, double throttleTempC)
    {
        if (double.IsNaN(currentTempC) || double.IsInfinity(currentTempC))
            throw new ArgumentOutOfRangeException(nameof(currentTempC), "La température mesurée doit être un nombre fini.");
        if (throttleTempC <= 0 || double.IsNaN(throttleTempC) || double.IsInfinity(throttleTempC))
            throw new ArgumentOutOfRangeException(nameof(throttleTempC), "Le point de throttling doit être strictement positif.");

        double headroomC = throttleTempC - currentTempC;

        ThermalHeadroom verdict =
            headroomC <= 0 ? ThermalHeadroom.Throttling
            : headroomC <= HotMarginC ? ThermalHeadroom.Hot
            : headroomC <= WarmMarginC ? ThermalHeadroom.Warm
            : ThermalHeadroom.Cool;

        string note = verdict switch
        {
            ThermalHeadroom.Cool =>
                "Marge thermique confortable. Une mesure dépend de la température ambiante, de la " +
                "charge et de la précision du capteur : c'est un instantané, pas un bilan du matériel.",
            ThermalHeadroom.Warm =>
                "Température correcte mais la marge se réduit sous forte charge. Rien à faire dans " +
                "l'immédiat ; un dépoussiérage et une bonne circulation d'air entretiennent la marge.",
            ThermalHeadroom.Hot =>
                $"Proche du point de throttling (marge {headroomC:0.#} °C). Vérifiez l'empoussièrement, " +
                "la circulation d'air et l'état de la pâte thermique. Ces actions restent manuelles et " +
                "guidées — l'application ne touche ni aux ventilateurs ni aux limites de puissance.",
            _ =>
                "Au point de throttling : le composant réduit ses fréquences pour se protéger, ce qui " +
                "coûte des performances. Dépoussiérage, circulation d'air et pâte thermique sont à " +
                "vérifier en priorité (actions manuelles et guidées)."
        };

        return new ThermalHeadroomResult(verdict, headroomC, currentTempC, throttleTempC, note);
    }
}

/// <summary>Result of <see cref="ThermalHeadroomAssessor.Assess"/>.</summary>
/// <param name="Verdict">Cool / Warm / Hot / Throttling.</param>
/// <param name="HeadroomC">ThrottleTempC − CurrentTempC, in °C (negative or zero means throttling).</param>
/// <param name="CurrentTempC">The measured temperature the verdict is based on.</param>
/// <param name="ThrottleTempC">The component's throttle point.</param>
/// <param name="Note">Honest, user-facing explanation.</param>
public sealed record ThermalHeadroomResult(
    ThermalHeadroom Verdict,
    double HeadroomC,
    double CurrentTempC,
    double ThrottleTempC,
    string Note);
