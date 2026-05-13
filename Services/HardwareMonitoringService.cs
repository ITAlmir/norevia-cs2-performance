using System;
using System.Linq;
using CS2PerformanceSystem.Helpers;

#if WINDOWS
using System.Management;
#endif

namespace CS2PerformanceSystem.Services
{
    public class HardwareMonitoringService
    {
        public double GetTotalPhysicalMemoryGb()
        {
            var (total, _) = NativeMemory.GetPhysicalMemoryBytes();
            if (total == 0) return 0;

            return Math.Round(total / (1024.0 * 1024.0 * 1024.0), 1);
        }

        public string GetGpuName()
        {
#if WINDOWS
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
                var names = searcher.Get()
                    .Cast<ManagementObject>()
                    .Select(m => m["Name"]?.ToString())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToList();

                // preskoči Basic adapter ako postoji nešto bolje
                var best = names.FirstOrDefault(n => !n!.Contains("Microsoft Basic", StringComparison.OrdinalIgnoreCase))
                           ?? names.FirstOrDefault();

                return best ?? "Unknown GPU";
            }
            catch
            {
                return "Unknown GPU";
            }
#else
            return "Unknown GPU";
#endif
        }
    }
}