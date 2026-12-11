namespace QueuingSimulator.Core.Rng;

/// <summary>
/// Seeded Linear Congruential Generator (Park–Miller "MINSTD"):
///   Z(i+1) = (A · Z(i)) mod M,  A = 48271, M = 2^31 − 1.
/// Deterministic for a given seed, independent of the .NET runtime.
/// </summary>
public sealed class Lcg : IRandomSource
{
    private const long A = 48271;
    private const long M = 2147483647; // 2^31 - 1
    private long _state;

    public Lcg(long seed)
    {
        long s = seed % M;
        if (s <= 0) s += M - 1; // state must lie in [1, M-1]
        _state = s;
    }

    /// <summary>Next raw integer in [1, M-1].</summary>
    public long NextInt()
    {
        _state = (A * _state) % M;
        return _state;
    }

    /// <summary>Uniform random number strictly inside (0, 1).</summary>
    public double NextDouble() => NextInt() / (double)M;

    public double NextR() => NextDouble();
}
