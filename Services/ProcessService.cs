using System.Diagnostics;
using System.Linq;

namespace CS2PerformanceSystem.Services
{
    public class ProcessService
    {
        public bool IsCS2Running()
        {
            return Process.GetProcessesByName("cs2").Any();
        }

        public bool IsSteamRunning()
        {
            return Process.GetProcessesByName("steam").Any();
        }
    }
}