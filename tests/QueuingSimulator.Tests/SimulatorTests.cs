using QueuingSimulator.Core.Distributions;
using QueuingSimulator.Core.Engine;
using QueuingSimulator.Core.Models;
using QueuingSimulator.Core.Rng;

namespace QueuingSimulator.Tests;

public class SamplerTests
{
    [Theory]
    [InlineData(DistributionType.Exponential, 2.0, 4.0)]   // exp: var = mean²
    [InlineData(DistributionType.Poisson, 3.0, 3.0)]       // poisson: var = mean
    [InlineData(DistributionType.Uniform, 2.0, 0.5)]
    [InlineData(DistributionType.Gamma, 2.0, 0.8)]
    [InlineData(DistributionType.Gamma, 1.0, 3.0)]         // shape < 1 path
    [InlineData(DistributionType.Normal, 5.0, 1.0)]        // truncation negligible
    public void MeanAndVarianceMatch(DistributionType type, double mean, double variance)
    {
        var rng = new Lcg(12345);
        const int n = 100_000;
        var xs = new double[n];
        for (int i = 0; i < n; i++) xs[i] = Sampler.Sample(type, mean, variance, rng);
        double m = xs.Average();
        double v = xs.Select(x => (x - m) * (x - m)).Sum() / (n - 1);
        Assert.InRange(m, mean * 0.97, mean * 1.03);
        Assert.InRange(v, variance * 0.93, variance * 1.07);
        Assert.All(xs, x => Assert.True(x >= 0));
    }

    [Fact]
    public void PoissonServiceNeverZero()
    {
        var rng = new Lcg(7);
        for (int i = 0; i < 10_000; i++)
            Assert.True(Sampler.Sample(DistributionType.Poisson, 0.5, 0, rng, allowZero: false) >= 1);
    }

    [Fact]
    public void LcgIsDeterministic()
    {
        var a = new Lcg(99); var b = new Lcg(99);
        for (int i = 0; i < 100; i++) Assert.Equal(a.NextDouble(), b.NextDouble());
    }
}

public class SimulatorTests
{
    private static SimulationConfig Cfg(int c = 1, bool prio = false) => new()
    {
        Servers = c,
        Model = c == 1 ? QueueModel.GG1 : QueueModel.GGc,
        PreemptivePriority = prio,
        SimulationTime = 100,
    };

    [Fact]
    public void SameSeedSameResults()
    {
        var cfg = new SimulationConfig { Model = QueueModel.MMc, Servers = 3, ArrivalRate = 2, ServiceRate = 1, SimulationTime = 200, Seed = 5 };
        var r1 = Simulator.Run(cfg);
        var r2 = Simulator.Run(cfg);
        Assert.Equal(r1.Customers.Count, r2.Customers.Count);
        Assert.Equal(r1.Metrics.AvgWaitTime, r2.Metrics.AvgWaitTime);
        Assert.Equal(r1.Metrics.AvgQueueLength, r2.Metrics.AvgQueueLength);
    }

    [Fact]
    public void HandCheckedFcfsSingleServer()
    {
        // arrivals 0,1,2 ; services 3,1,1  → starts 0,3,4 ; ends 3,4,5 ; waits 0,2,2
        var specs = new[] { new CustomerSpec(0, 3), new CustomerSpec(1, 1), new CustomerSpec(2, 1) };
        var r = Simulator.RunWith(Cfg(), specs);
        Assert.Equal(new[] { 3.0, 4.0, 5.0 }, r.Customers.Select(c => c.DepartureTime));
        Assert.Equal(new[] { 0.0, 2.0, 2.0 }, r.Customers.Select(c => c.WaitTime));
        Assert.Equal(4.0 / 3, r.Metrics.AvgWaitTime, 9);
        // queue: 0 on [0,1), 1 on [1,2), 2 on [2,3), 1 on [3,4), 0 on [4,5] → area 1+2+1 = 4 over 5
        Assert.Equal(4.0 / 5, r.Metrics.AvgQueueLength, 9);
        Assert.Equal(1.0, r.Metrics.Servers[0].Utilization, 9);
        Assert.Equal(200.0 / 3, r.Metrics.PercentWaiting, 9);
    }

    [Fact]
    public void HandCheckedFcfsTwoServersWithIdle()
    {
        // c=2: C1 (0,4) → S1 ; C2 (1,1) → S2 ends 2 ; C3 (5,1) → S1 at 5
        var specs = new[] { new CustomerSpec(0, 4), new CustomerSpec(1, 1), new CustomerSpec(5, 1) };
        var r = Simulator.RunWith(Cfg(2), specs);
        Assert.Equal(new[] { 1, 2, 1 }, r.Customers.Select(c => c.Segments[0].ServerId));
        Assert.All(r.Customers, c => Assert.Equal(0, c.WaitTime, 9));
        Assert.Equal(6, r.Metrics.EndTime);
        Assert.Equal(5.0 / 6, r.Metrics.Servers[0].Utilization, 9);
        Assert.Equal(1.0 / 6, r.Metrics.Servers[1].Utilization, 9);
    }

    [Fact]
    public void HandCheckedPreemptive()
    {
        // C1 P3 arrives 0, service 4. C2 P1 arrives 1, service 2 → preempts C1 at 1, runs 1–3.
        // C3 P2 arrives 2, service 1 → waits; queue order P2 before P3 (C1 has 3 remaining)
        // so after C2 (t=3) C3 runs 3–4, then C1 resumes 4–7.
        var specs = new[] { new CustomerSpec(0, 4, 3), new CustomerSpec(1, 2, 1), new CustomerSpec(2, 1, 2) };
        var r = Simulator.RunWith(Cfg(prio: true), specs);
        var c1 = r.Customers[0]; var c2 = r.Customers[1]; var c3 = r.Customers[2];
        Assert.Equal(3, c2.DepartureTime, 9);
        Assert.Equal(4, c3.DepartureTime, 9);
        Assert.Equal(7, c1.DepartureTime, 9);
        Assert.Equal(1, c1.TimesPreempted);
        Assert.Equal(2, c1.Segments.Count);
        Assert.True(c1.Segments[0].Preempted);
        Assert.Equal(3, c1.WaitTime, 9);   // TAT 7 − service 4
        Assert.Equal(1, r.Metrics.Preemptions);
    }

    [Fact]
    public void NoPreemptionAmongEqualPriority()
    {
        var specs = new[] { new CustomerSpec(0, 4, 2), new CustomerSpec(1, 1, 2) };
        var r = Simulator.RunWith(Cfg(prio: true), specs);
        Assert.Equal(0, r.Metrics.Preemptions);
        Assert.Equal(4, r.Customers[0].DepartureTime, 9);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(3, false)]
    [InlineData(1, true)]
    [InlineData(4, true)]
    public void InvariantsHoldOnRandomRuns(int c, bool prio)
    {
        var cfg = new SimulationConfig
        {
            Servers = c, Model = c == 1 ? QueueModel.GG1 : QueueModel.GGc, PreemptivePriority = prio,
            ArrivalRate = 0.9 * c, ServiceRate = 1, SimulationTime = 500, Seed = 2024,
            ArrivalDistribution = DistributionType.Gamma, ArrivalVariance = 0.5,
            ServiceDistribution = DistributionType.Uniform, ServiceVariance = 0.2,
        };
        var r = Simulator.Run(cfg);
        Assert.NotEmpty(r.Customers);
        foreach (var cu in r.Customers)
        {
            Assert.Equal(cu.ServiceTime, cu.Segments.Sum(s => s.Duration), 6);
            Assert.True(cu.DepartureTime >= cu.ArrivalTime + cu.ServiceTime - 1e-9);
            Assert.True(cu.ArrivalTime <= cfg.SimulationTime);
        }
        for (int s = 1; s <= c; s++)
        {
            var segs = r.Segments.Where(x => x.ServerId == s).OrderBy(x => x.Start).ToList();
            for (int i = 1; i < segs.Count; i++) Assert.True(segs[i].Start >= segs[i - 1].End - 1e-9);
        }
        Assert.All(r.Metrics.Servers, s => Assert.InRange(s.Utilization, 0, 1 + 1e-9));
    }

    [Fact]
    public void MM1MatchesTheory()
    {
        // λ=1, μ=2 → ρ=0.5, Wq = ρ/(μ−λ) = 0.5, Lq = ρ²/(1−ρ) = 0.5
        var cfg = new SimulationConfig { Model = QueueModel.MM1, Servers = 1, ArrivalRate = 1, ServiceRate = 2, SimulationTime = 15_000, Seed = 3 };
        var r = Simulator.Run(cfg);
        Assert.InRange(r.Metrics.AvgWaitTime, 0.43, 0.57);
        Assert.InRange(r.Metrics.AvgQueueLength, 0.43, 0.57);
        Assert.InRange(r.Metrics.AvgUtilization, 0.47, 0.53);
    }

    [Fact]
    public void FirstCustomerArrivesAtZeroWithZeroInterArrival()
    {
        var cfg = new SimulationConfig { Model = QueueModel.MMc, Servers = 2, ArrivalRate = 1, ServiceRate = 1, SimulationTime = 50, Seed = 42 };
        var r = Simulator.Run(cfg);
        Assert.Equal(0, r.Customers[0].ArrivalTime);
        Assert.Equal(0, r.Customers[0].InterArrivalTime);
        for (int i = 1; i < r.Customers.Count; i++)
            Assert.Equal(r.Customers[i].ArrivalTime - r.Customers[i - 1].ArrivalTime, r.Customers[i].InterArrivalTime, 9);
    }

    [Fact]
    public void AvgInterArrivalExcludesFirstCustomer()
    {
        var specs = new[] { new CustomerSpec(0, 1), new CustomerSpec(2, 1), new CustomerSpec(5, 1) };
        var r = Simulator.RunWith(Cfg(), specs);
        Assert.Equal(0, r.Customers[0].InterArrivalTime);
        Assert.Equal(2.5, r.Metrics.AvgInterArrivalTime, 9); // gaps 2 and 3
    }

    [Fact]
    public void ModelRules()
    {
        Assert.True(QueueModel.MM1.IsEnabledFor(1));
        Assert.False(QueueModel.MM1.IsEnabledFor(2));
        Assert.True(QueueModel.GGc.IsEnabledFor(3));
        Assert.False(QueueModel.MGc.IsEnabledFor(1));
        Assert.False(QueueModel.MM1.AllowsService(DistributionType.Normal));
        Assert.True(QueueModel.MG1.AllowsService(DistributionType.Normal));
        Assert.False(QueueModel.MG1.AllowsArrival(DistributionType.Gamma));
        Assert.True(QueueModel.GG1.AllowsArrival(DistributionType.Gamma));
        Assert.NotEmpty(new SimulationConfig { Model = QueueModel.MM1, Servers = 2 }.Validate());
    }
}

public class SystemLengthAndUnitTests
{
    private static SimulationConfig Cfg(int c = 1) => new() { Model = c == 1 ? QueueModel.MM1 : QueueModel.MMc, Servers = c, ArrivalRate = 1, ServiceRate = 1 };

    [Fact]
    public void HandCheckedSystemLength()
    {
        // arrivals 0,1,2 ; services 3,1,1 → in system: 1 on [0,1), 2 on [1,2), 3 on [2,3), 2 on [3,4), 1 on [4,5] → area 9 over 5
        var specs = new[] { new CustomerSpec(0, 3), new CustomerSpec(1, 1), new CustomerSpec(2, 1) };
        var r = Simulator.RunWith(Cfg(), specs);
        Assert.Equal(9.0 / 5, r.Metrics.AvgSystemLength, 9);
        Assert.Equal(r.Metrics.AvgQueueLength + r.Metrics.Servers.Sum(s => s.BusyTime) / r.Metrics.EndTime, r.Metrics.AvgSystemLength, 9);
    }

    [Fact]
    public void MM1SystemLengthMatchesTheory()
    {
        // λ=1, μ=2 → L = ρ/(1−ρ) = 1, and Little's law λ·W ≈ L
        var cfg = new SimulationConfig { Model = QueueModel.MM1, Servers = 1, ArrivalRate = 1, ServiceRate = 2, SimulationTime = 15_000, Seed = 3 };
        var r = Simulator.Run(cfg);
        Assert.InRange(r.Metrics.AvgSystemLength, 0.9, 1.1);
        Assert.InRange(r.Metrics.LittleL, 0.9, 1.1);
        Assert.InRange(r.Metrics.AvgSystemLength - r.Metrics.LittleL, -0.03, 0.03);
    }

    [Fact]
    public void MinutesToSecondsScalesTimesAndRates()
    {
        var cfg = new SimulationConfig { Model = QueueModel.MGc, Servers = 2, ArrivalRate = 0.33, ServiceRate = 0.21,
            ServiceDistribution = DistributionType.Normal, ServiceVariance = 2.1, SimulationTime = 120, Seed = 5, TimeUnit = TimeUnit.Minutes };
        var r = Simulator.Run(cfg);
        var s = TimeScaling.ToUnit(r, TimeUnit.Seconds);

        Assert.Equal(TimeUnit.Seconds, s.Config.TimeUnit);
        Assert.Equal(r.Config.SimulationTime * 60, s.Config.SimulationTime, 9);
        Assert.Equal(r.Config.ArrivalRate / 60, s.Config.ArrivalRate, 12);
        Assert.Equal(r.Config.ServiceVariance * 3600, s.Config.ServiceVariance, 9);
        Assert.Equal(r.Metrics.AvgWaitTime * 60, s.Metrics.AvgWaitTime, 9);
        Assert.Equal(r.Metrics.AvgTurnaroundSimulated * 60, s.Metrics.AvgTurnaroundSimulated, 9);
        Assert.Equal(r.Metrics.EndTime * 60, s.Metrics.EndTime, 9);
        Assert.Equal(r.Customers.Select(c => c.ArrivalTime * 60), s.Customers.Select(c => c.ArrivalTime));
        Assert.Equal(r.Customers.Select(c => c.WaitTime * 60).Select(x => Math.Round(x, 6)), s.Customers.Select(c => Math.Round(c.WaitTime, 6)));
        Assert.Equal(r.Segments.Select(x => x.End * 60), s.Segments.Select(x => x.End));
        // segments are shared between the result and its customers
        Assert.Same(s.Customers[0].Segments[0], s.Segments.First(x => x.CustomerId == 1));
        // unitless values unchanged
        Assert.Equal(r.Metrics.TrafficIntensity, s.Metrics.TrafficIntensity);
        Assert.Equal(r.Metrics.AvgQueueLength, s.Metrics.AvgQueueLength);
        Assert.Equal(r.Metrics.AvgSystemLength, s.Metrics.AvgSystemLength);
        Assert.Equal(r.Metrics.AvgUtilization, s.Metrics.AvgUtilization);
        Assert.Equal(r.Metrics.PercentWaiting, s.Metrics.PercentWaiting);
    }

    [Fact]
    public void RoundTripThroughHoursRestoresValues()
    {
        var cfg = new SimulationConfig { Model = QueueModel.MM1, Servers = 1, ArrivalRate = 1, ServiceRate = 1.25, SimulationTime = 60, Seed = 9 };
        var r = Simulator.Run(cfg);
        var back = TimeScaling.ToUnit(TimeScaling.ToUnit(r, TimeUnit.Hours), TimeUnit.Minutes);
        Assert.Equal(r.Metrics.AvgWaitTime, back.Metrics.AvgWaitTime, 9);
        Assert.Equal(r.Metrics.EndTime, back.Metrics.EndTime, 9);
        Assert.Equal(r.Config.ArrivalRate, back.Config.ArrivalRate, 9);
        Assert.Same(r, TimeScaling.ToUnit(r, TimeUnit.Minutes)); // same unit: nothing to do
    }
}
