using QueuingSimulator.Core.Distributions;
using QueuingSimulator.Core.Models;
using QueuingSimulator.Core.Rng;

namespace QueuingSimulator.Core.Engine;

/// <summary>Input for one customer when arrivals/service times are given explicitly.</summary>
public readonly record struct CustomerSpec(double ArrivalTime, double ServiceTime, int Priority = 1);

/// <summary>
/// Discrete-event simulator for a single shared queue feeding c identical servers.
/// Discipline: FCFS, or preemptive priority (FCFS within each priority class).
/// </summary>
public static class Simulator
{
    /// <summary>Generate customers from the config's distributions and seed, then simulate.</summary>
    public static SimulationResult Run(SimulationConfig config)
    {
        var errors = config.Validate();
        if (errors.Count > 0) throw new ArgumentException(string.Join(" ", errors));

        var (specs, truncated) = GenerateCustomers(config);
        return RunWith(config, specs, truncated);
    }

    public static (List<CustomerSpec> specs, bool truncated) GenerateCustomers(SimulationConfig config)
    {
        var rng = new Lcg(config.Seed);
        var specs = new List<CustomerSpec>();
        double meanInter = 1.0 / config.ArrivalRate;
        double meanService = 1.0 / config.ServiceRate;
        double t = 0;
        bool truncated = false;

        while (true)
        {
            // Customer 1 arrives at t = 0 (inter-arrival 0); later arrivals add a sampled gap.
            if (specs.Count > 0)
                t += Sampler.Sample(config.ArrivalDistribution, meanInter, config.ArrivalVariance, rng, allowZero: true);
            if (t > config.SimulationTime) break;
            if (specs.Count >= config.MaxCustomers) { truncated = true; break; }

            double service = Sampler.Sample(config.ServiceDistribution, meanService, config.ServiceVariance, rng, allowZero: false);
            int priority = config.PreemptivePriority
                ? 1 + (int)Math.Floor(rng.NextDouble() * config.PriorityLevels)
                : 1;
            specs.Add(new CustomerSpec(t, service, Math.Min(priority, config.PriorityLevels)));
        }
        return (specs, truncated);
    }

    private enum EventKind { Departure = 0, Arrival = 1 } // departures first at equal times

    private sealed class ServerState
    {
        public Customer? Current;
        public ServiceSegment? Segment;
        public int Version;
    }

    /// <summary>Simulate with explicit customers (must be sorted by arrival time).</summary>
    public static SimulationResult RunWith(SimulationConfig config, IReadOnlyList<CustomerSpec> specs, bool truncated = false)
    {
        int c = config.Servers;
        bool preemptive = config.PreemptivePriority;

        var customers = new List<Customer>(specs.Count);
        double prevArrival = 0;
        for (int i = 0; i < specs.Count; i++)
        {
            var s = specs[i];
            customers.Add(new Customer
            {
                Id = i + 1,
                Priority = preemptive ? s.Priority : 1,
                ArrivalTime = s.ArrivalTime,
                InterArrivalTime = i == 0 ? 0 : s.ArrivalTime - prevArrival,
                ServiceTime = s.ServiceTime,
                RemainingService = s.ServiceTime,
            });
            prevArrival = s.ArrivalTime;
        }

        var servers = Enumerable.Range(0, c).Select(_ => new ServerState()).ToArray();
        var segments = new List<ServiceSegment>();
        var queue = new List<Customer>();
        var timeline = new List<QueuePoint> { new(0, 0) };
        int preemptions = 0;

        // (time, kind, seq) ordering; payload: customer index for arrivals, (server, version) for departures.
        var events = new PriorityQueue<(EventKind kind, int a, int b), (double time, int kind, long seq)>();
        long seq = 0;
        foreach (var cu in customers)
            events.Enqueue((EventKind.Arrival, cu.Id - 1, 0), (cu.ArrivalTime, (int)EventKind.Arrival, seq++));

        void RecordQueue(double time)
        {
            var last = timeline[^1];
            if (last.Length == queue.Count) return;
            if (Math.Abs(last.Time - time) < 1e-12) timeline[^1] = new QueuePoint(time, queue.Count);
            else timeline.Add(new QueuePoint(time, queue.Count));
        }

        void Enqueue(Customer cu)
        {
            if (!preemptive) { queue.Add(cu); return; }
            // Ordered by (priority, arrival time, id): FCFS within a priority class.
            int idx = queue.FindIndex(q =>
                q.Priority > cu.Priority ||
                (q.Priority == cu.Priority && (q.ArrivalTime > cu.ArrivalTime ||
                    (q.ArrivalTime == cu.ArrivalTime && q.Id > cu.Id))));
            if (idx < 0) queue.Add(cu); else queue.Insert(idx, cu);
        }

        void StartService(int serverIdx, Customer cu, double time)
        {
            var srv = servers[serverIdx];
            var seg = new ServiceSegment
            {
                ServerId = serverIdx + 1,
                CustomerId = cu.Id,
                Priority = cu.Priority,
                Start = time,
                End = time + cu.RemainingService,
            };
            segments.Add(seg);
            cu.Segments.Add(seg);
            srv.Current = cu;
            srv.Segment = seg;
            srv.Version++;
            events.Enqueue((EventKind.Departure, serverIdx, srv.Version),
                (time + cu.RemainingService, (int)EventKind.Departure, seq++));
        }

        while (events.TryDequeue(out var ev, out var key))
        {
            double now = key.time;
            if (ev.kind == EventKind.Arrival)
            {
                var cu = customers[ev.a];
                cu.QueueLengthOnArrival = queue.Count;

                int free = Array.FindIndex(servers, s => s.Current is null);
                if (free >= 0)
                {
                    StartService(free, cu, now);
                }
                else if (preemptive)
                {
                    // Victim: worst priority in service; ties → most recently started.
                    int victimIdx = -1;
                    for (int i = 0; i < c; i++)
                    {
                        var cur = servers[i].Current!;
                        if (victimIdx < 0) { victimIdx = i; continue; }
                        var best = servers[victimIdx].Current!;
                        if (cur.Priority > best.Priority ||
                            (cur.Priority == best.Priority && servers[i].Segment!.Start > servers[victimIdx].Segment!.Start))
                            victimIdx = i;
                    }
                    var victim = servers[victimIdx].Current!;
                    if (victim.Priority > cu.Priority)
                    {
                        var seg = servers[victimIdx].Segment!;
                        seg.End = now;
                        seg.Preempted = true;
                        victim.RemainingService -= now - seg.Start;
                        if (victim.RemainingService < 1e-12) victim.RemainingService = 0;
                        victim.TimesPreempted++;
                        preemptions++;
                        servers[victimIdx].Current = null;
                        servers[victimIdx].Segment = null;
                        Enqueue(victim);
                        StartService(victimIdx, cu, now); // bumps version → stale departure ignored
                    }
                    else
                    {
                        Enqueue(cu);
                    }
                }
                else
                {
                    Enqueue(cu);
                }
            }
            else // departure
            {
                var srv = servers[ev.a];
                if (srv.Version != ev.b || srv.Current is null) continue; // stale (preempted)
                var cu = srv.Current;
                cu.RemainingService = 0;
                cu.DepartureTime = now;
                srv.Current = null;
                srv.Segment = null;

                if (queue.Count > 0)
                {
                    var next = queue[0];
                    queue.RemoveAt(0);
                    StartService(ev.a, next, now);
                }
            }
            RecordQueue(now);
        }

        var metrics = MetricsCalculator.Compute(config, customers, segments, timeline, preemptions);
        return new SimulationResult
        {
            Config = config,
            Customers = customers,
            Segments = segments,
            QueueTimeline = timeline,
            Metrics = metrics,
            Truncated = truncated,
        };
    }
}
