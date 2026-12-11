namespace QueuingSimulator.Core.Models;

public sealed class ServiceSegment
{
    public int ServerId { get; init; }      // 1-based
    public int CustomerId { get; init; }
    public int Priority { get; init; }
    public double Start { get; init; }
    public double End { get; set; }
    /// <summary>True if this segment ended because the customer was preempted.</summary>
    public bool Preempted { get; set; }
    public double Duration => End - Start;
}

public sealed class Customer
{
    public int Id { get; init; }             // 1-based
    public int Priority { get; init; } = 1;  // 1 = highest
    public double ArrivalTime { get; init; }
    public double InterArrivalTime { get; init; }
    public double ServiceTime { get; init; }

    /// <summary>Random numbers R used for this customer's inter-arrival time (none for customer 1).</summary>
    public IReadOnlyList<double> ArrivalR { get; init; } = Array.Empty<double>();
    /// <summary>How the inter-arrival time was worked out from R.</summary>
    public string ArrivalWorking { get; init; } = "";
    /// <summary>Random numbers R used for this customer's service time.</summary>
    public IReadOnlyList<double> ServiceR { get; init; } = Array.Empty<double>();
    /// <summary>How the service time was worked out from R.</summary>
    public string ServiceWorking { get; init; } = "";

    public double RemainingService { get; internal set; }
    public List<ServiceSegment> Segments { get; } = new();

    public double ServiceStart => Segments.Count > 0 ? Segments[0].Start : double.NaN;
    public double DepartureTime { get; internal set; } = double.NaN;
    public int TimesPreempted { get; internal set; }

    /// <summary>Turnaround time W = departure − arrival.</summary>
    public double TurnaroundTime => DepartureTime - ArrivalTime;

    /// <summary>Total time spent waiting in queue (includes waiting after preemption).</summary>
    public double WaitTime => Math.Max(0, TurnaroundTime - ServiceTime);

    /// <summary>Response time: arrival until first service.</summary>
    public double ResponseTime => ServiceStart - ArrivalTime;

    public int QueueLengthOnArrival { get; internal set; }

    public IEnumerable<int> ServersUsed => Segments.Select(s => s.ServerId).Distinct();
}
