using QueuingSimulator.Core.Models;

namespace QueuingSimulator.Core.Engine;

/// <summary>
/// Converts a finished simulation result to another time unit. The simulation itself runs in the
/// input unit (Poisson samples are integers, so inputs cannot simply be rescaled and re-run);
/// afterwards every time is multiplied by k and every rate divided by k, where
/// k = minutes per source unit / minutes per target unit. Unitless values (ρ, Lq, L, %, counts) stay the same.
/// </summary>
public static class TimeScaling
{
    public static SimulationResult ToUnit(SimulationResult r, TimeUnit target)
    {
        var source = r.Config.TimeUnit;
        if (source == target) return r;
        double k = source.MinutesIn() / target.MinutesIn();

        var c = r.Config;
        var config = new SimulationConfig
        {
            Model = c.Model, Servers = c.Servers, Seed = c.Seed, TimeUnit = target,
            ArrivalLimit = c.ArrivalLimit, SimulationTime = c.SimulationTime * k,
            PreemptivePriority = c.PreemptivePriority, PriorityLevels = c.PriorityLevels,
            ArrivalRate = c.ArrivalRate / k, ArrivalDistribution = c.ArrivalDistribution, ArrivalVariance = c.ArrivalVariance * k * k,
            ServiceRate = c.ServiceRate / k, ServiceDistribution = c.ServiceDistribution, ServiceVariance = c.ServiceVariance * k * k,
            MaxCustomers = c.MaxCustomers,
        };

        // Segments are shared between the result and the customers, so map each one once.
        var segMap = new Dictionary<ServiceSegment, ServiceSegment>(ReferenceEqualityComparer.Instance);
        ServiceSegment Seg(ServiceSegment s)
        {
            if (!segMap.TryGetValue(s, out var n))
            {
                n = new ServiceSegment
                {
                    ServerId = s.ServerId, CustomerId = s.CustomerId, Priority = s.Priority,
                    Start = s.Start * k, End = s.End * k, Preempted = s.Preempted,
                };
                segMap[s] = n;
            }
            return n;
        }

        var customers = r.Customers.Select(cu =>
        {
            var n = new Customer
            {
                Id = cu.Id, Priority = cu.Priority,
                ArrivalTime = cu.ArrivalTime * k, InterArrivalTime = cu.InterArrivalTime * k, ServiceTime = cu.ServiceTime * k,
                RemainingService = cu.RemainingService * k, DepartureTime = cu.DepartureTime * k,
                TimesPreempted = cu.TimesPreempted, QueueLengthOnArrival = cu.QueueLengthOnArrival,
                // R values and working stay as generated (in the input unit).
                ArrivalR = cu.ArrivalR, ArrivalWorking = cu.ArrivalWorking,
                ServiceR = cu.ServiceR, ServiceWorking = cu.ServiceWorking,
            };
            foreach (var s in cu.Segments) n.Segments.Add(Seg(s));
            return n;
        }).ToList();
        var segments = r.Segments.Select(Seg).ToList();
        var timeline = r.QueueTimeline.Select(p => new QueuePoint(p.Time * k, p.Length)).ToList();

        var m = r.Metrics;
        var metrics = new SimulationMetrics
        {
            TrafficIntensity = m.TrafficIntensity,
            AvgWaitTime = m.AvgWaitTime * k,
            AvgServiceTime = m.AvgServiceTime * k,
            TheoreticalServiceTime = m.TheoreticalServiceTime * k,
            AvgTurnaroundFormula = m.AvgTurnaroundFormula * k,
            AvgTurnaroundSimulated = m.AvgTurnaroundSimulated * k,
            AvgQueueLength = m.AvgQueueLength,
            AvgSystemLength = m.AvgSystemLength,
            LittleL = m.LittleL,
            PercentWaiting = m.PercentWaiting,
            AvgUtilization = m.AvgUtilization,
            AvgInterArrivalTime = m.AvgInterArrivalTime * k,
            AvgResponseTime = m.AvgResponseTime * k,
            MaxQueueLength = m.MaxQueueLength,
            CustomersServed = m.CustomersServed,
            Preemptions = m.Preemptions,
            EndTime = m.EndTime * k,
            Servers = m.Servers.Select(s => new ServerStats
            {
                ServerId = s.ServerId, BusyTime = s.BusyTime * k, IdleTime = s.IdleTime * k,
                Utilization = s.Utilization, CustomersServed = s.CustomersServed,
            }).ToList(),
        };

        return new SimulationResult
        {
            Config = config, Customers = customers, Segments = segments,
            QueueTimeline = timeline, Metrics = metrics, Truncated = r.Truncated,
            PoissonTable = r.PoissonTable,
        };
    }
}
