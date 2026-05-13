using System;
using System.Diagnostics;
using CS2PerformanceSystem.Helpers;

namespace CS2PerformanceSystem.Services
{
    public class SystemMonitoringService
    {
        private readonly PerformanceCounter cpuCounter;

        public SystemMonitoringService()
        {
            cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            cpuCounter.NextValue();
        }

        public double GetCpuUsage()
        {
            return Math.Round(cpuCounter.NextValue(), 1);
        }

        public double GetRamUsage()
        {
            var (total, avail) = NativeMemory.GetPhysicalMemoryBytes();
            if (total == 0) return 0;

            var used = total - avail;
            var percent = (used / (double)total) * 100.0;
            return Math.Round(percent, 1);
        }
    }
}