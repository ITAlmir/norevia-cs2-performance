namespace CS2PerformanceSystem.Models
{
    public class PerformanceProfile
    {
        public string Name { get; set; } = string.Empty;
        public int FpsCap { get; set; }
        public bool LowLatencyMode { get; set; }
        public bool OptimizeNetwork { get; set; }
        public bool NvidiaBoost { get; set; }
    }
}