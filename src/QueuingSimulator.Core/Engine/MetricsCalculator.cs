using QueuingSimulator.Core.Models;

namespace QueuingSimulator.Core.Engine;

public static class MetricsCalculator
{
    public const double WaitEpsilon = 1e-9;

    public static SimulationMetrics Compute(
        SimulationConfig config,
        IReadOnlyList<Customer> customers,
        IReadOnlyList<ServiceSegment> segments,
        IReadOnlyList<QueuePoint> timeline,
        int preemptions)
    {
        int n = customers.Count;
        double endTime = n > 0 ? customers.Max(c => c.DepartureTime) : config.SimulationTime;
        if (endTime <= 0) endTime = config.SimulationTime;

        double avgWait = n > 0 ? customers.Average(c => c.WaitTime) : 0;
        double avgService = n > 0 ? customers.Average(c => c.ServiceTime) : 0;
        double avgTat = n > 0 ? customers.Average(c => c.TurnaroundTime) : 0;
        // Customer 1's inter-arrival is 0 by convention, so it is excluded from the average.
        double avgInter = n > 1 ? customers.Skip(1).Average(c => c.InterArrivalTime) : 0;
        double avgResponse = n > 0 ? customers.Average(c => c.ResponseTime) : 0;
        double pctWaiting = n > 0 ? 100.0 * customers.Count(c => c.WaitTime > WaitEpsilon) / n : 0;

        // Time-weighted average queue length: ∫ Lq(t) dt / endTime.
        double area = 0;
        int maxQ = 0;
        for (int i = 0; i < timeline.Count; i++)
        {
            double t0 = timeline[i].Time;
            double t1 = i + 1 < timeline.Count ? timeline[i + 1].Time : endTime;
            area += timeline[i].Length * Math.Max(0, t1 - t0);
            maxQ = Math.Max(maxQ, timeline[i].Length);
        }
        double lq = endTime > 0 ? area / endTime : 0;

        var servers = new List<ServerStats>();
        for (int s = 1; s <= config.Servers; s++)
        {
            var segs = segments.Where(x => x.ServerId == s).ToList();
            double busy = segs.Sum(x => x.Duration);
            servers.Add(new ServerStats
            {
                ServerId = s,
                BusyTime = busy,
                IdleTime = Math.Max(0, endTime - busy),
                Utilization = endTime > 0 ? busy / endTime : 0,
                CustomersServed = segs.Where(x => !x.Preempted).Select(x => x.CustomerId).Distinct().Count(),
            });
        }

        // Time-weighted number in system: the queue area plus the in-service area (= total busy time).
        double busyArea = servers.Sum(s => s.BusyTime);
        double l = endTime > 0 ? lq + busyArea / endTime : 0;

        double theoService = 1.0 / config.ServiceRate;
        return new SimulationMetrics
        {
            TrafficIntensity = config.TrafficIntensity,
            AvgWaitTime = avgWait,
            AvgServiceTime = avgService,
            TheoreticalServiceTime = theoService,
            AvgTurnaroundFormula = avgWait + theoService,
            AvgTurnaroundSimulated = avgTat,
            AvgQueueLength = lq,
            AvgSystemLength = l,
            LittleL = config.ArrivalRate * avgTat,
            PercentWaiting = pctWaiting,
            AvgUtilization = servers.Count > 0 ? servers.Average(s => s.Utilization) : 0,
            AvgInterArrivalTime = avgInter,
            AvgResponseTime = avgResponse,
            MaxQueueLength = maxQ,
            CustomersServed = n,
            Preemptions = preemptions,
            EndTime = endTime,
            Servers = servers,
        };
    }
}
