namespace CS2PerformanceSystem.Models
{
    public class SystemStats
    {
        public double CpuUsage { get; set; }
        public double GpuUsage { get; set; }
        public double RamUsage { get; set; }
        public int CurrentFps { get; set; }
        public int Ping { get; set; }

        public string GpuName { get; set; } = "";
        public double TotalRamGb { get; set; }
        public string CpuName { get; set; } = "";
    }
}