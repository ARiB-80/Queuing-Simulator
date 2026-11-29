using QueuingSimulator.Core.Rng;

namespace QueuingSimulator.Core.Distributions;

/// <summary>
/// Draws random variates with a given mean (and variance where applicable).
/// For inter-arrival times mean = 1/λ; for service times mean = 1/μ.
/// </summary>
public static class Sampler
{
    private const int MaxResample = 10_000;

    /// <param name="allowZero">If false, zero samples (e.g. Poisson 0) are resampled.</param>
    public static double Sample(DistributionType type, double mean, double variance, Lcg rng, bool allowZero = true)
    {
        if (mean <= 0) throw new ArgumentOutOfRangeException(nameof(mean), "Mean must be > 0.");
        return type switch
        {
            DistributionType.Exponential => Exponential(mean, rng),
            DistributionType.Poisson => Poisson(mean, rng, allowZero),
            DistributionType.Normal => TruncatedNormal(mean, RequireVariance(variance), rng),
            DistributionType.Uniform => Uniform(mean, RequireVariance(variance), rng),
            DistributionType.Gamma => Gamma(mean, RequireVariance(variance), rng),
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };
    }

    private static double RequireVariance(double v) =>
        v > 0 ? v : throw new ArgumentOutOfRangeException(nameof(v), "Variance must be > 0.");

    /// <summary>Inverse-transform: X = −mean · ln(U).</summary>
    public static double Exponential(double mean, Lcg rng) => -mean * Math.Log(rng.NextDouble());

    /// <summary>
    /// Integer-valued Poisson variate with the given mean (Knuth for small means,
    /// normal approximation for large means).
    /// </summary>
    public static double Poisson(double mean, Lcg rng, bool allowZero = true)
    {
        for (int attempt = 0; attempt < MaxResample; attempt++)
        {
            int k;
            if (mean < 30)
            {
                double l = Math.Exp(-mean), p = 1.0;
                k = 0;
                do { k++; p *= rng.NextDouble(); } while (p > l);
                k -= 1;
            }
            else
            {
                k = (int)Math.Round(mean + Math.Sqrt(mean) * StandardNormal(rng));
                if (k < 0) k = 0;
            }
            if (k > 0 || allowZero) return k;
        }
        return 1;
    }

    /// <summary>Box–Muller standard normal.</summary>
    public static double StandardNormal(Lcg rng)
    {
        double u1 = rng.NextDouble(), u2 = rng.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }

    /// <summary>Normal(mean, variance) truncated to positive values (resampled).</summary>
    public static double TruncatedNormal(double mean, double variance, Lcg rng)
    {
        double sd = Math.Sqrt(variance);
        for (int i = 0; i < MaxResample; i++)
        {
            double x = mean + sd * StandardNormal(rng);
            if (x > 0) return x;
        }
        return mean;
    }

    /// <summary>
    /// Uniform(a, b) with the given mean and variance: Var = (b−a)²/12 ⇒ half-width = √(3·Var).
    /// The lower bound is clamped at 0 so times are never negative.
    /// </summary>
    public static double Uniform(double mean, double variance, Lcg rng)
    {
        var (a, b) = UniformBounds(mean, variance);
        return a + (b - a) * rng.NextDouble();
    }

    public static (double a, double b) UniformBounds(double mean, double variance)
    {
        double h = Math.Sqrt(3.0 * variance);
        return (Math.Max(0, mean - h), mean + h);
    }

    /// <summary>
    /// Gamma with given mean m and variance v: shape k = m²/v, scale θ = v/m.
    /// Marsaglia–Tsang method (with the U^(1/k) boost for k &lt; 1).
    /// </summary>
    public static double Gamma(double mean, double variance, Lcg rng)
    {
        double shape = mean * mean / variance;
        double scale = variance / mean;
        return GammaShape(shape, rng) * scale;
    }

    private static double GammaShape(double k, Lcg rng)
    {
        if (k < 1)
        {
            double u = rng.NextDouble();
            return GammaShape(k + 1, rng) * Math.Pow(u, 1.0 / k);
        }
        double d = k - 1.0 / 3.0, c = 1.0 / Math.Sqrt(9.0 * d);
        while (true)
        {
            double x, v;
            do { x = StandardNormal(rng); v = 1.0 + c * x; } while (v <= 0);
            v = v * v * v;
            double u = rng.NextDouble();
            if (u < 1 - 0.0331 * x * x * x * x) return d * v;
            if (Math.Log(u) < 0.5 * x * x + d * (1 - v + Math.Log(v))) return d * v;
        }
    }
}
