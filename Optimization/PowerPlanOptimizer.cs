using CS2PerformanceSystem.Services;

namespace CS2PerformanceSystem.Optimization
{
    public class PowerPlanOptimizer
    {
        private readonly CommandRunner runner;

        // GUID za "High performance" (uglavnom isti na Windows 10/11)
        private const string HighPerfGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

        public PowerPlanOptimizer(CommandRunner runner)
        {
            this.runner = runner;
        }

        public OptimizationResult ApplyHighPerformance()
        {
            var (code, outp) = runner.Run("powercfg", $"/setactive {HighPerfGuid}");
            return new OptimizationResult
            {
                Success = code == 0,
                Title = "Power Plan: High Performance",
                Details = code == 0 ? "Activated successfully." : outp
            };
        }
    }
}