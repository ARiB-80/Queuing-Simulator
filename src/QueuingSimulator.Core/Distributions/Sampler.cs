using System.Globalization;
using QueuingSimulator.Core.Rng;

namespace QueuingSimulator.Core.Distributions;

/// <summary>A generated time, the random numbers R it used, and the working.</summary>
public sealed record Variate(double Value, IReadOnlyList<double> R, string Working);

/// <summary>The parameters a distribution's formula uses, worked out from the mean and variance.</summary>
public sealed record DistributionParams(DistributionType Type, double Mean, double Variance)
{
    /// <summary>Uniform: a = m − √(3σ²), b = m + √(3σ²); a is kept ≥ 0.</summary>
    public (double a, double b) UniformBounds => Sampler.UniformBounds(Mean, Variance);

    /// <summary>Normal: σ = √σ².</summary>
    public double StdDev => Math.Sqrt(Variance);

    /// <summary>Gamma: whole-number shape k = round(m²/σ²) (1 to 50).</summary>
    public int GammaShape => Math.Clamp((int)Math.Round(Mean * Mean / Variance), 1, Sampler.MaxGammaShape);

    /// <summary>Gamma: scale θ = m / k, so the mean stays m.</summary>
    public double GammaScale => Mean / GammaShape;
}

/// <summary>
/// Turns random numbers R into times with each distribution's formula.
/// Inter-arrival times use mean 1/λ; service times use mean 1/μ.
/// </summary>
public static class Sampler
{
    public const int MaxGammaShape = 50;
    private const int MaxRedraws = 1000;

    /// <summary>
    /// Next time. For arrivals, Poisson / Exponential (M) uses the Poisson table (pass it in);
    /// for service it uses X = −μ · ln(R).
    /// </summary>
    public static Variate Next(DistributionParams d, IRandomSource rng, bool arrival, IReadOnlyList<PoissonRow>? table = null)
    {
        if (!(d.Mean > 0)) throw new ArgumentOutOfRangeException(nameof(d), "Mean must be > 0.");
        if (d.Type.NeedsVariance() && !(d.Variance > 0))
            throw new ArgumentOutOfRangeException(nameof(d), "Variance must be > 0.");

        return d.Type switch
        {
            DistributionType.Markovian when arrival => PoissonLookup(table ?? PoissonTable.Build(d.Mean), rng),
            DistributionType.Markovian => Exponential(d.Mean, rng),
            DistributionType.Uniform => Uniform(d.UniformBounds.a, d.UniformBounds.b, rng),
            DistributionType.Normal => Normal(d.Mean, d.StdDev, rng),
            DistributionType.Gamma => Gamma(d.GammaShape, d.GammaScale, rng),
            _ => throw new ArgumentOutOfRangeException(nameof(d)),
        };
    }

    /// <summary>The formula, with this distribution's numbers filled in.</summary>
    public static string Formula(DistributionParams d, bool arrival)
    {
        if (!(d.Mean > 0)) return "";
        if (d.Type.NeedsVariance() && !(d.Variance > 0)) return "";
        switch (d.Type)
        {
            case DistributionType.Markovian when arrival:
                return $"x where Lookup(x) ≤ R ≤ Cumulative(x)   (Poisson table, λ = {N(d.Mean)})";
            case DistributionType.Markovian:
                return $"X = −μ · ln(R) = −{N(d.Mean)} · ln(R)";
            case DistributionType.Uniform:
                var (a, b) = d.UniformBounds;
                return $"X = a + (b − a) · R   (a = {N(a)}, b = {N(b)})";
            case DistributionType.Normal:
                return $"X = μ + σ · √(−2 ln R₁) · cos(2π R₂)   (μ = {N(d.Mean)}, σ = {N(d.StdDev)}; negatives drawn again)";
            case DistributionType.Gamma:
                return $"X = −θ · ln(R₁ · … · Rₖ)   (k = {d.GammaShape}, θ = {N(d.GammaScale)})";
            default:
                return "";
        }
    }

    /// <summary>Poisson table: x where Lookup(x) ≤ R ≤ Cumulative(x).</summary>
    public static Variate PoissonLookup(IReadOnlyList<PoissonRow> table, IRandomSource rng)
    {
        double r = rng.NextR();
        var row = PoissonTable.Lookup(table, r);
        return new Variate(row.X, new[] { r }, $"{N(r)} lies in {N(row.Lookup)} – {N(row.Cumulative)} → x = {row.X}");
    }

    /// <summary>X = −μ · ln(R), μ = mean.</summary>
    public static Variate Exponential(double mean, IRandomSource rng)
    {
        double r = NonZero(rng);
        double x = -mean * Math.Log(r);
        return new Variate(x, new[] { r }, $"−{N(mean)} × ln({N(r)}) = {N(x)}");
    }

    /// <summary>X = a + (b − a) · R.</summary>
    public static Variate Uniform(double a, double b, IRandomSource rng)
    {
        double r = rng.NextR();
        double x = a + (b - a) * r;
        return new Variate(x, new[] { r }, $"{N(a)} + ({N(b)} − {N(a)}) × {N(r)} = {N(x)}");
    }

    /// <summary>X = μ + σ · √(−2 ln R₁) · cos(2π R₂). Negative values are drawn again.</summary>
    public static Variate Normal(double mean, double sd, IRandomSource rng)
    {
        var used = new List<double>();
        for (int attempt = 0; attempt < MaxRedraws; attempt++)
        {
            double r1 = NonZero(rng), r2 = rng.NextR();
            used.Add(r1); used.Add(r2);
            double x = mean + sd * Math.Sqrt(-2 * Math.Log(r1)) * Math.Cos(2 * Math.PI * r2);
            if (x >= 0)
            {
                string w = $"{N(mean)} + {N(sd)} × √(−2 ln {N(r1)}) × cos(2π × {N(r2)}) = {N(x)}";
                if (attempt > 0) w += $" (after {attempt} negative draw{(attempt == 1 ? "" : "s")})";
                return new Variate(x, used, w);
            }
        }
        throw new InvalidOperationException("Could not draw a non-negative Normal time. The mean is too small compared with σ.");
    }

    /// <summary>X = −θ · ln(R₁ · R₂ · … · Rₖ).</summary>
    public static Variate Gamma(int k, double theta, IRandomSource rng)
    {
        var used = new List<double>();
        double product = 1;
        for (int i = 0; i < k; i++)
        {
            double r = NonZero(rng);
            used.Add(r);
            product *= r;
        }
        double x = -theta * Math.Log(product);
        return new Variate(x, used, $"−{N(theta)} × ln({string.Join(" × ", used.Select(N))}) = {N(x)}");
    }

    public static (double a, double b) UniformBounds(double mean, double variance)
    {
        double h = Math.Sqrt(3.0 * variance);
        return (Math.Max(0, mean - h), mean + h);
    }

    /// <summary>Next R that is not 0 (ln 0 is undefined).</summary>
    private static double NonZero(IRandomSource rng)
    {
        for (int i = 0; i < MaxRedraws; i++)
        {
            double r = rng.NextR();
            if (r > 0) return r;
        }
        throw new InvalidOperationException("The random number generator keeps producing 0.");
    }

    /// <summary>Number with up to 4 decimals.</summary>
    public static string N(double v) => Math.Round(v, 4).ToString("0.####", CultureInfo.InvariantCulture);
}
