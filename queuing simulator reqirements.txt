create a Queuing Simulator


- Select Queue Model 
 - M/M/1 (enable if c = 1)
 - M/G/1 (enable if c = 1)
 - G/G/1 (enable if c = 1)
 
 - M/M/c (enable if c > 1)
 - M/G/c (enable if c > 1)
 - G/G/c (enable if c > 1)

- number of server, c
- enter seed value

- with priority (prementive) / without priority.

- Simulation Time (T) (Fixed) (max time for arrival)

note: queuing pricipal is FCFS

- Select Arrival Distribution
 - enter lambda: Rate (λ)(arrivals per unit time)

- Distribution Type
   - Exponential
   - Poisson
   - Normal (input variance)
   - Uniform (input variance)
   - Gamma (input variance)

- Select Service Distribution
 - enter mew: Rate (μ)(service per unit time)

- Distribution Type
   - Exponential
   - Poisson
   - Normal (input variance)
   - Uniform (input variance)
   - Gamma (input variance)

- calculate
 Traffic Intensity ρ: ρ = λ/(c·μ)
 Avg Wait Time (Wq)
 Avg Service Time - Simulated μ⁻¹
 Avg Turnaround (W): W = Wq + 1/μ
 Avg Queue Length(Lq)
 % Customers Waiting
 Server Utilization (for each server)
 

 

- Final output shows all calculated values; gantt chart for all servers showing their arival, departure, and idle times; Graphs for wait time, arival or interarival time vs time graph, turn around time, and queue length graph.


Use this project as a reference : https://simulator-607.vercel.app/  Github:https://github.com/KhanRameen/Simulator-607
