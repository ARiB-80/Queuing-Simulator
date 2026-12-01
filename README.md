# Queuing Simulator (C# · Blazor WebAssembly)

A discrete-event queuing simulator that runs entirely in the browser.

- Models: **M/M/1, M/G/1, G/G/1** (c = 1) and **M/M/c, M/G/c, G/G/c** (c > 1)
- Arrival and service distributions: Exponential, Poisson, Normal, Uniform and Gamma. Normal, Uniform and Gamma take a variance.
- λ and μ can each be entered as a **rate** (per time unit) or as a **mean time** (mean time between arrivals 1/λ, mean service time 1/μ). The simulation uses rate = 1/mean.
- Seeded Park–Miller LCG, so the same seed always gives the same results.
- **Time units:** choose seconds, minutes or hours for the inputs (λ and μ per unit, T, and variances in unit²). Results can be shown in any of the three: the finished run is converted, not re-simulated, so the same customers are shown in the new unit.
- Fixed simulation time **T**: there are no arrivals after T, but customers already in the system are still served.
- Discipline: **FCFS**, optionally with **preemptive priority**. Priorities run from 1 to 3 (1 is highest) and are drawn from the seed. FCFS applies within each priority class. A preempted customer resumes its remaining service later.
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
| `src/QueuingSimulator.Core/Rng/Lcg.cs` | Seeded random number generator |
| `src/QueuingSimulator.Core/Distributions/Sampler.cs` | Samples each distribution from a mean and variance |
| `src/QueuingSimulator.Core/Engine/Simulator.cs` | Event-driven simulation, FCFS and preemptive |
| `src/QueuingSimulator.Core/Engine/MetricsCalculator.cs` | Computes the performance measures |
| `src/QueuingSimulator.Core/Engine/TimeScaling.cs` | Converts a finished result to seconds, minutes or hours |
| `src/QueuingSimulator.Web/Pages/Home.razor` | Input form and results tabs |
| `src/QueuingSimulator.Web/Components/` | Gantt chart (SVG), metrics, table, Chart.js wrapper |

## Sampling notes

Inter-arrival times have mean 1/λ, and service times have mean 1/μ.

- **Poisson**: integer-valued with that mean. A zero inter-arrival time means two customers arrive together. A zero service time is redrawn.
- **Normal**: truncated to positive values.
- **Uniform**: a = m − √(3σ²) and b = m + √(3σ²).
- **Gamma**: shape k = m²/σ² and scale θ = σ²/m.
