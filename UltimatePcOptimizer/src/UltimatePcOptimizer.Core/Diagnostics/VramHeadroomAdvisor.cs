namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>How much video memory (VRAM) headroom remains on the GPU (thème matériel/affichage, fiche 20).</summary>
public enum VramHeadroom
{
    /// <summary>Usage is at or below <see cref="VramHeadroomAdvisor.ComfortableMaxRatio"/> of the VRAM.</summary>
    Comfortable,

    /// <summary>Usage is above <see cref="VramHeadroomAdvisor.ComfortableMaxRatio"/> but at or below <see cref="VramHeadroomAdvisor.TightMaxRatio"/> — little room left for spikes.</summary>
    Tight,

    /// <summary>Usage is above <see cref="VramHeadroomAdvisor.TightMaxRatio"/> — the GPU is spilling to system RAM over PCIe.</summary>
    Insufficient
}

/// <summary>
/// Pure advisor: given the GPU's total VRAM and the amount currently in use (both
/// <b>measured</b>), it reports how much video-memory headroom remains and classifies it
/// Comfortable / Tight / Insufficient. It is the video-memory sibling of
/// <see cref="ThermalHeadroomAssessor"/> (thermal) and <see cref="UploadHeadroomAdvisor"/>
/// (upstream link): the headroom, not the raw number, is what matters — 7 GB used on a 8 GB
/// card is tight, the same 7 GB on a 24 GB card is nothing.
///
/// <para>When VRAM saturates, the driver keeps textures and buffers in system RAM and streams
/// them across the PCIe bus on demand. That shows up as texture pop-in, asset-streaming
/// stutter and sharp frametime spikes — not as a clean drop to a predictable FPS number.</para>
///
/// <para>The measurement itself (reading total and used VRAM from the GPU) lives on the Windows
/// side, through a vendor API, and is marked 🔲; this class only reasons about the numbers it
/// is given. Honesty (fiche 00): GUIDED only — it never changes a game's graphics settings and
/// never promises an FPS figure. The actions it suggests (lower texture quality, drop a
/// high-resolution texture pack, lower render resolution) stay the user's to make, and the
/// benefit is framed as steadier frametimes and fewer streaming hitches. Megabytes throughout,
/// exactly as the GPU reports them.</para>
/// </summary>
public static class VramHeadroomAdvisor
{
    /// <summary>At or below this fraction of the VRAM, usage is <see cref="VramHeadroom.Comfortable"/>.</summary>
    public const double ComfortableMaxRatio = 0.80;

    /// <summary>Above <see cref="ComfortableMaxRatio"/> and at or below this, usage is <see cref="VramHeadroom.Tight"/>; above it, <see cref="VramHeadroom.Insufficient"/>.</summary>
    public const double TightMaxRatio = 0.92;

    /// <summary>
    /// Assesses <paramref name="usedVramMb"/> of video memory in use against the GPU's
    /// <paramref name="totalVramMb"/> total VRAM.
    /// </summary>
    /// <param name="totalVramMb">Total VRAM on the GPU in MB. Must be &gt; 0 and finite.</param>
    /// <param name="usedVramMb">VRAM currently in use in MB. Must be &gt;= 0 and finite. May exceed
    /// <paramref name="totalVramMb"/> when the driver is already spilling to system RAM, which
    /// yields a usage ratio above 1 and an <see cref="VramHeadroom.Insufficient"/> verdict.</param>
    public static VramHeadroomAdvice Advise(double totalVramMb, double usedVramMb)
    {
        if (totalVramMb <= 0 || double.IsNaN(totalVramMb) || double.IsInfinity(totalVramMb))
            throw new ArgumentOutOfRangeException(nameof(totalVramMb), "La quantité de VRAM totale doit être strictement positive.");
        if (usedVramMb < 0 || double.IsNaN(usedVramMb) || double.IsInfinity(usedVramMb))
            throw new ArgumentOutOfRangeException(nameof(usedVramMb), "La VRAM utilisée ne peut pas être négative.");

        double usageRatio = usedVramMb / totalVramMb;
        double freeVramMb = totalVramMb - usedVramMb;

        VramHeadroom verdict =
            usageRatio > TightMaxRatio ? VramHeadroom.Insufficient
            : usageRatio > ComfortableMaxRatio ? VramHeadroom.Tight
            : VramHeadroom.Comfortable;

        // The amount of VRAM that stays at or under the comfortable ceiling for this card.
        double recommendedMaxUsageMb = Math.Round(totalVramMb * ComfortableMaxRatio, 0);

        string note = verdict switch
        {
            VramHeadroom.Comfortable =>
                "La mémoire vidéo garde une marge confortable. Une mesure dépend du jeu, de la " +
                "résolution et des réglages du moment : c'est un instantané, pas un bilan de la carte.",
            VramHeadroom.Tight =>
                $"La VRAM est bien remplie : il reste peu de marge pour les pics (nouvelle zone, " +
                $"textures haute résolution). Pour rester sous ~{ComfortableMaxRatio * 100:0} % " +
                $"(≈ {recommendedMaxUsageMb:0} Mo), vous pouvez baisser d'un cran la qualité des " +
                "textures ou la résolution. Conseil guidé : l'application ne modifie pas les " +
                "réglages du jeu, et le gain porte sur la régularité du frametime, pas sur le FPS.",
            _ =>
                $"La VRAM est saturée : le pilote déborde vers la mémoire système via le bus PCIe, " +
                $"ce qui provoque du micro-saccadage et l'apparition tardive des textures. Baissez " +
                $"la qualité des textures, retirez un pack de textures haute résolution ou réduisez " +
                $"la résolution pour revenir sous ~{recommendedMaxUsageMb:0} Mo. Conseil guidé : à " +
                "faire dans les réglages du jeu ; l'application n'y touche pas."
        };

        return new VramHeadroomAdvice(
            verdict,
            TotalVramMb: totalVramMb,
            UsedVramMb: usedVramMb,
            FreeVramMb: freeVramMb,
            UsageRatio: usageRatio,
            RecommendedMaxUsageMb: recommendedMaxUsageMb,
            Note: note);
    }
}

/// <summary>Result of <see cref="VramHeadroomAdvisor.Advise"/>.</summary>
/// <param name="Verdict">Comfortable / Tight / Insufficient.</param>
/// <param name="TotalVramMb">The GPU's total VRAM the verdict is based on, in MB.</param>
/// <param name="UsedVramMb">The measured VRAM in use, in MB.</param>
/// <param name="FreeVramMb">TotalVramMb − UsedVramMb, in MB (negative when the driver is spilling to system RAM).</param>
/// <param name="UsageRatio">UsedVramMb ÷ TotalVramMb.</param>
/// <param name="RecommendedMaxUsageMb">VRAM usage that stays at the comfortable ceiling for this card.</param>
/// <param name="Note">Honest, guided, user-facing explanation.</param>
public sealed record VramHeadroomAdvice(
    VramHeadroom Verdict,
    double TotalVramMb,
    double UsedVramMb,
    double FreeVramMb,
    double UsageRatio,
    double RecommendedMaxUsageMb,
    string Note);
