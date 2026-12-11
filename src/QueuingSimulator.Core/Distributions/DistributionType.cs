namespace QueuingSimulator.Core.Distributions;

public enum DistributionType
{
    /// <summary>
    /// Poisson / Exponential (M). Arrivals: Poisson table lookup. Service: X = −μ · ln(R).
    /// </summary>
    Markovian,
    Normal,
    Uniform,
    Gamma,
}

public static class DistributionTypeExtensions
{
    /// <summary>Whether the distribution needs a user-supplied variance.</summary>
    public static bool NeedsVariance(this DistributionType t) =>
        t is DistributionType.Normal or DistributionType.Uniform or DistributionType.Gamma;

    /// <summary>Markovian (memoryless / Poisson-process) distribution.</summary>
    public static bool IsMarkovian(this DistributionType t) => t == DistributionType.Markovian;

    public static string DisplayName(this DistributionType t) => t switch
    {
        DistributionType.Markovian => "Poisson / Exponential (M)",
        _ => t.ToString(),
    };
}
