using QueuingSimulator.Core.Distributions;

namespace QueuingSimulator.Core.Models;

/// <summary>Queue length (customers waiting, not in service) from <see cref="Time"/> until the next point.</summary>
public readonly record struct QueuePoint(double Time, int Length);

public sealed class ServerStats
{
    public int ServerId { get; init; }
    public double BusyTime { get; init; }
    public double IdleTime { get; init; }
    public double Utilization { get; init; }
    public int CustomersServed { get; init; }
}

public sealed class SimulationMetrics
{
    public double TrafficIntensity { get; init; }          // ρ = λ/(cμ)
    public double AvgWaitTime { get; init; }               // Wq (simulated)
    public double AvgServiceTime { get; init; }            // simulated μ⁻¹
    public double TheoreticalServiceTime { get; init; }    // 1/μ
    public double AvgTurnaroundFormula { get; init; }      // W = Wq + 1/μ
    public double AvgTurnaroundSimulated { get; init; }    // mean(departure − arrival)
    public double AvgQueueLength { get; init; }            // Lq (time-weighted)
    public double AvgSystemLength { get; init; }           // L (time-weighted: in queue + in service)
    public double LittleL { get; init; }                   // λ · W (Little's law check)
    public double PercentWaiting { get; init; }            // % customers with wait > 0
    public double AvgUtilization { get; init; }
    public double AvgInterArrivalTime { get; init; }
    public double AvgResponseTime { get; init; }
    public int MaxQueueLength { get; init; }
    public int CustomersServed { get; init; }
    public int Preemptions { get; init; }
    public double EndTime { get; init; }
    public List<ServerStats> Servers { get; init; } = new();
}

public sealed class SimulationResult
{
    public required SimulationConfig Config { get; init; }
    public required List<Customer> Customers { get; init; }
    public required List<ServiceSegment> Segments { get; init; }
    public required List<QueuePoint> QueueTimeline { get; init; }
    public required SimulationMetrics Metrics { get; init; }
    public bool Truncated { get; init; }

    /// <summary>The Poisson lookup table used (mean inter-arrival time as λ), or null if none was used.</summary>
    public IReadOnlyList<PoissonRow>? PoissonTable { get; init; }
}
