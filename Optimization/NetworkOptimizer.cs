using CS2PerformanceSystem.Services;

namespace CS2PerformanceSystem.Optimization
{
    public class NetworkOptimizer
    {
        private readonly CommandRunner runner;

        public NetworkOptimizer(CommandRunner runner)
        {
            this.runner = runner;
        }

        public OptimizationResult ApplyTcpTweaks()
        {
            // netsh commands
            var cmds = new (string args, string label)[]
            {
                ("interface tcp set heuristics disabled", "TCP heuristics: disabled"),
                ("interface tcp set global autotuninglevel=normal", "TCP autotuning: normal"),
                ("interface tcp set global ecncapability=disabled", "ECN: disabled"),
                ("interface tcp set global chimney=disabled", "Chimney: disabled")
            };

            foreach (var c in cmds)
            {
                var (code, outp) = runner.Run("netsh", c.args);
                if (code != 0)
                {
                    return new OptimizationResult
                    {
                        Success = false,
                        Title = "Network TCP Tweaks",
                        Details = $"Failed at: {c.label}\n{outp}"
                    };
                }
            }

            return new OptimizationResult
            {
                Success = true,
                Title = "Network TCP Tweaks",
                Details = "Applied successfully."
            };
        }
    }
}