namespace QueuingSimulator.Core.Distributions;

/// <summary>One row of the Poisson lookup table.</summary>
public sealed record PoissonRow(int X, double P, double Cumulative, double Lookup);

/// <summary>
/// Poisson lookup table for inter-arrival times:
///   P(x) = e^(−λ) λˣ / x!,  Cumulative = P(0) + … + P(x),
///   Lookup = previous Cumulative (4 decimals) + 0.0001, and 0 for x = 0.
/// Rows continue until Cumulative ≥ 0.9999. A random R with Lookup ≤ R ≤ Cumulative gives x.
/// λ here is the mean inter-arrival time.
/// </summary>
public static class PoissonTable
{
    public const double Threshold = 0.9999;
    public const double MaxLambda = 100;

    public static IReadOnlyList<PoissonRow> Build(double lambda)
    {
        if (!(lambda > 0) || lambda > MaxLambda)
            throw new ArgumentOutOfRangeException(nameof(lambda), $"λ must be greater than 0 and at most {MaxLambda}.");

        var rows = new List<PoissonRow>();
        double p = Math.Exp(-lambda);   // P(0) = e^(−λ)
        double cumulative = 0;
        for (int x = 0; ; x++)
        {
            if (x > 0) p = p * lambda / x;   // P(x) = P(x − 1) · λ / x
            double lookup = x == 0 ? 0 : Math.Round(Math.Round(cumulative, 4) + 0.0001, 4);
            cumulative += p;
            rows.Add(new PoissonRow(x, p, cumulative, lookup));
            if (cumulative >= Threshold) break;
        }
        return rows;
    }

    /// <summary>The row where Lookup ≤ R ≤ Cumulative (Cumulative taken to 4 decimals).</summary>
    public static PoissonRow Lookup(IReadOnlyList<PoissonRow> table, double r)
    {
        foreach (var row in table)
            if (r <= Math.Round(row.Cumulative, 4) + 1e-9) return row;
        return table[^1];
    }
}
