namespace CS2PerformanceSystem.Services
{
    public class ResetService
    {
        private readonly CommandRunner runner;

        // Balanced GUID (Windows standard)
        private const string BalancedGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";

        public ResetService(CommandRunner runner)
        {
            this.runner = runner;
        }

        public (bool ok, string msg) ResetPowerPlanToBalanced()
        {
            var (code, outp) = runner.Run("powercfg", $"/setactive {BalancedGuid}");
            return (code == 0, code == 0 ? "Power plan set to Balanced." : outp);
        }

        public (bool ok, string msg) ResetTcpDefaults()
        {
            // netsh reset (safe)
            var (code, outp) = runner.Run("netsh", "int ip reset");
            if (code != 0) return (false, outp);

            var (code2, outp2) = runner.Run("netsh", "winsock reset");
            if (code2 != 0) return (false, outp2);

            return (true, "TCP/IP and Winsock reset. Restart PC recommended.");
        }
    }
}