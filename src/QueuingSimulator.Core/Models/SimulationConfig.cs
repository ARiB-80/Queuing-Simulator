using QueuingSimulator.Core.Distributions;

namespace QueuingSimulator.Core.Models;

public sealed class SimulationConfig
{
    public QueueModel Model { get; set; } = QueueModel.MM1;
    public int Servers { get; set; } = 1;
    public long Seed { get; set; } = 42;

    /// <summary>Unit that λ, μ (per unit), T and the variances (unit²) are expressed in.</summary>
    public TimeUnit TimeUnit { get; set; } = TimeUnit.Minutes;

    /// <summary>Fixed simulation time T: no arrivals after T (customers already in system are served).</summary>
    public double SimulationTime { get; set; } = 60;

    /// <summary>Preemptive priority (1 = highest, 3 = lowest; FCFS within a class).</summary>
    public bool PreemptivePriority { get; set; }
    public int PriorityLevels { get; set; } = 3;

    public double ArrivalRate { get; set; } = 1.0;      // λ
    public DistributionType ArrivalDistribution { get; set; } = DistributionType.Exponential;
    public double ArrivalVariance { get; set; } = 0.25;

    public double ServiceRate { get; set; } = 1.25;      // μ
    public DistributionType ServiceDistribution { get; set; } = DistributionType.Exponential;
    public double ServiceVariance { get; set; } = 0.25;

    /// <summary>Safety limit so a huge λ·T cannot freeze the browser.</summary>
    public int MaxCustomers { get; set; } = 20_000;

    public double TrafficIntensity => ArrivalRate / (Servers * ServiceRate);

    public List<string> Validate()
    {
        var errors = new List<string>();
        if (Servers < 1) errors.Add("Number of servers c must be at least 1.");
        if (!Model.IsEnabledFor(Servers))
            errors.Add($"{Model.DisplayName()} is not available for c = {Servers}.");
        if (SimulationTime <= 0) errors.Add("Simulation time T must be greater than 0.");
        if (ArrivalRate <= 0) errors.Add("Arrival rate λ must be greater than 0.");
        if (ServiceRate <= 0) errors.Add("Service rate μ must be greater than 0.");
        if (ArrivalDistribution.NeedsVariance() && ArrivalVariance <= 0)
            errors.Add("Arrival variance must be greater than 0.");
        if (ServiceDistribution.NeedsVariance() && ServiceVariance <= 0)
            errors.Add("Service variance must be greater than 0.");
        if (!Model.AllowsArrival(ArrivalDistribution))
            errors.Add($"{Model.DisplayName()} requires a Markovian (Exponential/Poisson) arrival distribution.");
        if (!Model.AllowsService(ServiceDistribution))
            errors.Add($"{Model.DisplayName()} requires a Markovian (Exponential/Poisson) service distribution.");
        if (PriorityLevels < 1) errors.Add("Priority levels must be at least 1.");
        return errors;
    }
}
