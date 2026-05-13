using System.Management;

namespace CS2PerformanceSystem.Services
{
    public static class SystemInfoService
    {
        private static string? _cpuNameCached;

        public static string GetCpuName()
        {
            if (!string.IsNullOrWhiteSpace(_cpuNameCached))
                return _cpuNameCached!;

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var name = (obj["Name"]?.ToString() ?? "").Trim();
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        _cpuNameCached = name;
                        return name;
                    }
                }
            }
            catch { }

            _cpuNameCached = "Unknown CPU";
            return _cpuNameCached;
        }
    }
}