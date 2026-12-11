using QueuingSimulator.Core.Distributions;

namespace QueuingSimulator.Core.Models;

/// <summary>How the number of customers is decided.</summary>
public enum ArrivalLimit
{
    /// <summary>Arrivals continue until time T (no arrival after T).</summary>
    UntilTime,
    /// <summary>No time limit: one customer per row of the Poisson table for the mean inter-arrival time.</summary>
    PoissonTableRows,
}

public sealed class SimulationConfig
{
    public QueueModel Model { get; set; } = QueueModel.MM1;
    public int Servers { get; set; } = 1;
    public long Seed { get; set; } = 42;

    /// <summary>Unit that λ, μ (per unit), T and the variances (unit²) are expressed in.</summary>
    public TimeUnit TimeUnit { get; set; } = TimeUnit.Minutes;

    /// <summary>Whether arrivals stop at time T, or the customer count comes from the Poisson table.</summary>
    public ArrivalLimit ArrivalLimit { get; set; } = ArrivalLimit.UntilTime;

    /// <summary>Fixed simulation time T: no arrivals after T (customers already in system are served).</summary>
    public double SimulationTime { get; set; } = 60;

    /// <summary>Preemptive priority (1 = highest, 3 = lowest; FCFS within a class).</summary>
    public bool PreemptivePriority { get; set; }
    public int PriorityLevels { get; set; } = 3;

    public double ArrivalRate { get; set; } = 1.0;      // λ
    public DistributionType ArrivalDistribution { get; set; } = DistributionType.Markovian;
    public double ArrivalVariance { get; set; } = 0.25;

    public double ServiceRate { get; set; } = 1.25;      // μ
    public DistributionType ServiceDistribution { get; set; } = DistributionType.Markovian;
    public double ServiceVariance { get; set; } = 0.25;

    /// <summary>Safety limit so a huge λ·T cannot freeze the browser.</summary>
    public int MaxCustomers { get; set; } = 20_000;

    public double TrafficIntensity => ArrivalRate / (Servers * ServiceRate);

    /// <summary>Mean time between arrivals, 1/λ (the λ of the Poisson table).</summary>
    public double MeanInterArrival => 1.0 / ArrivalRate;

    /// <summary>Mean service time, 1/μ.</summary>
    public double MeanService => 1.0 / ServiceRate;

    /// <summary>The Poisson table is used for M arrivals and for the "no time limit" customer count.</summary>
    public bool UsesPoissonTable =>
        ArrivalDistribution.IsMarkovian() || ArrivalLimit == ArrivalLimit.PoissonTableRows;

    public List<string> Validate()
    {
        var errors = new List<string>();
        if (Servers < 1) errors.Add("Number of servers c must be at least 1.");
        if (!Model.IsEnabledFor(Servers))
            errors.Add($"{Model.DisplayName()} is not available for c = {Servers}.");
        if (ArrivalLimit == ArrivalLimit.UntilTime && SimulationTime <= 0)
            errors.Add("Simulation time T must be greater than 0.");
        if (ArrivalRate <= 0) errors.Add("Arrival rate λ must be greater than 0.");
        else if (UsesPoissonTable && MeanInterArrival > Distributions.PoissonTable.MaxLambda)
            errors.Add($"The Poisson table needs a mean time between arrivals of at most {Distributions.PoissonTable.MaxLambda}.");
        if (ServiceRate <= 0) errors.Add("Service rate μ must be greater than 0.");
        if (ArrivalDistribution.NeedsVariance() && ArrivalVariance <= 0)
            errors.Add("Arrival variance must be greater than 0.");
        if (ServiceDistribution.NeedsVariance() && ServiceVariance <= 0)
            errors.Add("Service variance must be greater than 0.");
        if (!Model.AllowsArrival(ArrivalDistribution))
            errors.Add($"{Model.DisplayName()} requires the Poisson / Exponential (M) arrival distribution.");
        if (!Model.AllowsService(ServiceDistribution))
            errors.Add($"{Model.DisplayName()} requires the Poisson / Exponential (M) service distribution.");
        if (PriorityLevels < 1) errors.Add("Priority levels must be at least 1.");
        return errors;
    }
}
