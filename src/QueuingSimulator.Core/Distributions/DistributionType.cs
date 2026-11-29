namespace QueuingSimulator.Core.Distributions;

public enum DistributionType
{
    Exponential,
    Poisson,
    Normal,
    Uniform,
    Gamma,
}

public static class DistributionTypeExtensions
{
    /// <summary>Whether the distribution needs a user-supplied variance.</summary>
    public static bool NeedsVariance(this DistributionType t) =>
        t is DistributionType.Normal or DistributionType.Uniform or DistributionType.Gamma;

    /// <summary>Markovian (memoryless / Poisson-process) distributions.</summary>
    public static bool IsMarkovian(this DistributionType t) =>
        t is DistributionType.Exponential or DistributionType.Poisson;
}
