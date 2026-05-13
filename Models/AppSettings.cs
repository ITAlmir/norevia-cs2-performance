namespace CS2PerformanceSystem.Models
{
    public class AppSettings
    {
        public bool ApplyHighPerformancePowerPlan { get; set; } = true;
        public bool ApplyTcpTweaks { get; set; } = true;
        public bool AutoApplyOnCS2Start { get; set; } = false;

        public string CS2LaunchOptions { get; set; } = "-novid -high";

        public bool StartWithWindows { get; set; } = false;
        public bool MinimizeToTray { get; set; } = true;
        public bool AutoWriteSteamLaunchOptions { get; set; } = true;
    }
}