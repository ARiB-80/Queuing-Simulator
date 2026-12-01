namespace QueuingSimulator.Core.Models;

/// <summary>Unit of time for inputs (λ, μ per unit; T; variances in unit²) and for displayed results.</summary>
public enum TimeUnit { Seconds, Minutes, Hours }

public static class TimeUnitExtensions
{
    /// <summary>How many minutes one unit is.</summary>
    public static double MinutesIn(this TimeUnit unit) => unit switch
    {
        TimeUnit.Seconds => 1.0 / 60.0,
        TimeUnit.Minutes => 1.0,
        TimeUnit.Hours => 60.0,
        _ => throw new ArgumentOutOfRangeException(nameof(unit)),
    };

    public static string Label(this TimeUnit unit) => unit switch
    {
        TimeUnit.Seconds => "sec",
        TimeUnit.Minutes => "min",
        TimeUnit.Hours => "hr",
        _ => unit.ToString(),
    };

    public static string Name(this TimeUnit unit) => unit switch
    {
        TimeUnit.Seconds => "Seconds",
        TimeUnit.Minutes => "Minutes",
        TimeUnit.Hours => "Hours",
        _ => unit.ToString(),
    };
}
