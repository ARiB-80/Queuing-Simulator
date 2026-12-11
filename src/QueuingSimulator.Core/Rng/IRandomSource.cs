namespace QueuingSimulator.Core.Rng;

/// <summary>Gives random numbers R between 0 and 1.</summary>
public interface IRandomSource
{
    double NextR();
}

/// <summary>
/// "Ran#" like a calculator: a random number between 0 and 1 with 4 decimals, never exactly 1.
/// The seed is picked at random on every run, so each run gets new numbers.
/// </summary>
public sealed class RanHash : IRandomSource
{
    private readonly Random _random;

    public RanHash(int seed) => _random = new Random(seed);

    /// <summary>How many random numbers have been used so far.</summary>
    public int Count { get; private set; }

    public double NextR()
    {
        Count++;
        double r = Math.Round(_random.NextDouble(), 4);
        return Math.Min(r, 0.9999);
    }
}
