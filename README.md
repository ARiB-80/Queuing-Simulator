# Queuing Simulator (C# · Blazor WebAssembly)

A discrete-event queuing simulator that runs entirely in the browser.

- Models: **M/M/1, M/G/1, G/G/1** (c = 1) and **M/M/c, M/G/c, G/G/c** (c > 1)
- Arrival and service distributions: **Poisson / Exponential (M)**, Normal, Uniform and Gamma. Normal, Uniform and Gamma take a variance.
- λ and μ can each be entered as a **mean time** (the default: mean time between arrivals 1/λ, mean service time 1/μ) or as a **rate** per time unit.
- New random numbers on every run (the seed is picked at random and hidden). Each R has 4 decimals; arrivals, service and priority each use their own stream.
- **Time units:** choose seconds, minutes or hours for the inputs (λ and μ per unit, T, and variances in unit²). Results can be shown in any of the three: the finished run is converted, not re-simulated, so the same customers are shown in the new unit.
- Simulation time **T**: either **until time T** (no arrivals after T; customers already in the system are still served) or **no time limit**, where there is one customer per row of the Poisson table (mean 2.65 gives 12 customers).
- Discipline: **FCFS**, optionally with **preemptive priority**. Priorities run from 1 to 3 (1 is highest) and are drawn at random. FCFS applies within each priority class. A preempted customer resumes its remaining service later.
- Outputs:
  - ρ, Wq, simulated μ⁻¹, W = Wq + 1/μ, time-weighted Lq, time-weighted L (number in system, checked against Little’s law λ·W), % customers waiting, and utilization for each server.
  - A Gantt chart with arrivals, departures, idle gaps and preempted segments.
  - Graphs: wait time, inter-arrival time vs time, turnaround time, and queue length vs time.
  - A customer table.

## Run

```bash
dotnet run --project src/QueuingSimulator.Web --launch-profile http   # http://localhost:5001
dotnet test                                                            # engine unit tests
dotnet publish src/QueuingSimulator.Web -c Release -o publish          # static site in publish/wwwroot
```

## Deploy (GitHub Pages)

Live site: **https://arib-80.github.io/Queuing-Simulator/**

`.github/workflows/deploy-pages.yml` builds and deploys on every push to `main`. It does the following:
1. Runs the tests.
2. Publishes the app.
3. Rewrites `<base href>` to `/<repo-name>/`.
4. Adds `.nojekyll` (otherwise Jekyll would drop `_framework/`).
5. Copies `index.html` to `404.html`.

One-time setup: in the repo, go to **Settings → Pages → Build and deployment → Source** and choose **GitHub Actions**.
After that, `git push` is enough. You can also re-run the workflow manually from the **Actions** tab.

## Layout

| Path | Purpose |
|---|---|
| `src/QueuingSimulator.Core/Rng/IRandomSource.cs` | Random numbers R (4 decimals) |
| `src/QueuingSimulator.Core/Distributions/PoissonTable.cs` | Poisson lookup table for inter-arrival times |
| `src/QueuingSimulator.Core/Distributions/Sampler.cs` | Turns R into times with each distribution's formula |
| `src/QueuingSimulator.Core/Engine/Simulator.cs` | Event-driven simulation, FCFS and preemptive |
| `src/QueuingSimulator.Core/Engine/MetricsCalculator.cs` | Computes the performance measures |
| `src/QueuingSimulator.Core/Engine/TimeScaling.cs` | Converts a finished result to seconds, minutes or hours |
| `src/QueuingSimulator.Web/Pages/Home.razor` | Input form and results tabs |
| `src/QueuingSimulator.Web/Components/` | Gantt chart (SVG), metrics, table, Chart.js wrapper |

## How times are generated

Customer 1 arrives at 0, and each later arrival = previous arrival + inter-arrival time. The app shows the formula under each distribution, a **How values were generated** card with the Poisson lookup table, and the random numbers R for every customer in the table.

**Inter-arrival times** (mean m = 1/λ):
- **Poisson / Exponential (M)**: Poisson table lookup. P(x) = e^−λ λˣ / x!, with Cumulative and Lookup (the previous row's Cumulative + 0.0001; 0 for x = 0). Rows continue until Cumulative ≥ 0.9999. An R with Lookup ≤ R ≤ Cumulative gives x. Here λ is the mean time between arrivals.
- **Uniform**: X = a + (b − a)·R, with a = m − √(3σ²) and b = m + √(3σ²).
- **Normal**: Box–Muller, X = m + σ·√(−2 ln R₁)·cos(2π R₂). Negative values are drawn again.
- **Gamma**: X = −θ·ln(R₁·…·Rₖ), with k = round(m²/σ²) (1 to 50) and θ = m/k.

**Service times** (mean m = 1/μ) use the same formulas with their own random numbers, except that **Poisson / Exponential (M)** uses X = −m·ln(R).
