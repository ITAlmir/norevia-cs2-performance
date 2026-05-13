using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace CS2PerformanceSystem.Services
{
    public class GpuMonitoringService
    {
        private readonly List<PerformanceCounter> _counters = new();
        private bool _initialized;

        public string DebugInfo { get; private set; } = "";

        public void Initialize()
        {
            if (_initialized) return;

            try
            {
                var cat = new PerformanceCounterCategory("GPU Engine");
                var instances = cat.GetInstanceNames();

                // Uzimamo 3D engine instance
                var filtered = instances
                    .Where(n => n.Contains("engtype_3D", StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                foreach (var inst in filtered)
                {
                    var pc = new PerformanceCounter("GPU Engine", "Utilization Percentage", inst);
                    pc.NextValue(); // warmup
                    _counters.Add(pc);
                }

                DebugInfo = $"GPU Engine instances: total={instances.Length}, 3D={filtered.Length}";
                _initialized = true;
            }
            catch (Exception ex)
            {
                DebugInfo = "GPU counters not available: " + ex.Message;
                _initialized = true;
            }
        }

        public double GetGpuUsage()
        {
            if (!_initialized) Initialize();
            if (_counters.Count == 0) return 0;

            double sum = 0;

            foreach (var c in _counters)
            {
                try { sum += c.NextValue(); }
                catch { }
            }

            // često sum može preći 100 zbog više engine instanci
            if (sum < 0) sum = 0;
            if (sum > 100) sum = 100;

            return Math.Round(sum, 1);
        }
    }
}