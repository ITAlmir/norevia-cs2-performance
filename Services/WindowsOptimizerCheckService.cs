using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Win32;
using CS2PerformanceSystem.Models;
using System.Management;
using System.Runtime.InteropServices;

namespace CS2PerformanceSystem.Services
{
    public class WindowsOptimizerCheckService
    {
        public List<AnalyzerFinding> Run(bool isPrime)
        {
            var list = new List<AnalyzerFinding>();

            // 1) Game Mode
            try
            {
                var gm = ReadDword(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "AllowAutoGameMode");
                var gm2 = ReadDword(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "AutoGameModeEnabled");
                bool gameModeOn = (gm == 1) || (gm2 == 1);

                list.Add(new AnalyzerFinding
                {
                    Severity = gameModeOn ? "Success" : "Warning",
                    Title = "Windows Game Mode",
                    Details = gameModeOn ? "Game Mode is ON." : "Game Mode is OFF. Recommended to enable for gaming."
                });
            }
            catch
            {
                list.Add(new AnalyzerFinding { Severity = "Info", Title = "Windows Game Mode", Details = "Could not read Game Mode status." });
            }

            // 2) HAGS
            try
            {
                var hags = ReadDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode");
                // 2 = enabled (common), 1 = disabled, null = default/unknown
                string hagsTxt = hags == null ? "Unknown/default" : (hags == 2 ? "ON" : "OFF");
                list.Add(new AnalyzerFinding
                {
                    Severity = (hags == 2) ? "Success" : "Info",
                    Title = "Hardware-accelerated GPU scheduling (HAGS)",
                    Details = $"HAGS is {hagsTxt}."
                });
            }
            catch
            {
                list.Add(new AnalyzerFinding { Severity = "Info", Title = "HAGS", Details = "Could not read HAGS status." });
            }

            // 2.5) Active Power Plan
            try
            {
                var plan = TryGetActivePowerPlanName();
                list.Add(new AnalyzerFinding
                {
                    Severity = plan.ToLowerInvariant().Contains("high") ? "Success" : "Info",
                    Title = "Active Power Plan",
                    Details = $"Current plan: {plan}"
                });
            }
            catch
            {
                list.Add(new AnalyzerFinding { Severity = "Info", Title = "Active Power Plan", Details = "Could not read active power plan." });
            }

            // 3) Memory Integrity (Core isolation)
            if (isPrime)
            {
                try
                {
                    var mi = ReadDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled");
                    bool on = mi == 1;
                    list.Add(new AnalyzerFinding
                    {
                        Severity = on ? "Warning" : "Success",
                        Title = "Memory Integrity",
                        Details = on ? "ON (can impact performance on some systems)." : "OFF."
                    });
                }
                catch
                {
                    list.Add(new AnalyzerFinding { Severity = "Info", Title = "Memory Integrity", Details = "Could not read status." });
                }
            }

            // 4) GPU driver (basic via WMI fallback: dxdiag would be heavy)
            try
            {
                // Minimal approach: show Windows version info
                list.Add(new AnalyzerFinding
                {
                    Severity = "Info",
                    Title = "Windows version",
                    Details = Environment.OSVersion.VersionString
                });
            }


            catch { }

            // 5) GPU driver info
            try
            {
                var (gpu, ver, date) = TryGetGpuDriverInfo();
                list.Add(new AnalyzerFinding
                {
                    Severity = "Info",
                    Title = "GPU driver",
                    Details = $"{gpu} | Version: {ver} | Date: {date}"
                });
            }
            catch
            {
                list.Add(new AnalyzerFinding { Severity = "Info", Title = "GPU driver", Details = "Could not read GPU driver info." });
            }

            // 6) Common overlays / background helpers
            try
            {
                bool discord = IsAnyProcessRunning("discord");
                bool xbox = IsAnyProcessRunning("gamebar", "gamingservices", "xboxgamebar");
                bool nvidia = IsAnyProcessRunning("nvidia_share", "nvcontainer");
                bool steam = IsAnyProcessRunning("steam"); // info

                var overlays = new List<string>();
                if (discord) overlays.Add("Discord");
                if (xbox) overlays.Add("Xbox Game Bar");
                if (nvidia) overlays.Add("NVIDIA Overlay");
                if (steam) overlays.Add("Steam");

                if (overlays.Count == 0)
                {
                    list.Add(new AnalyzerFinding
                    {
                        Severity = "Success",
                        Title = "Background overlays",
                        Details = "No common overlay processes detected."
                    });
                }
                else
                {
                    list.Add(new AnalyzerFinding
                    {
                        Severity = isPrime ? "Warning" : "Info",
                        Title = "Background overlays",
                        Details = "Detected: " + string.Join(", ", overlays) + ". Overlays can impact stability on some systems."
                    });
                }
            }
            catch
            {
                list.Add(new AnalyzerFinding { Severity = "Info", Title = "Background overlays", Details = "Could not check overlay processes." });
            }

            return list;

        }

        private static int? ReadDword(string path, string name)
        {
            // supports HKEY_CURRENT_USER and HKEY_LOCAL_MACHINE paths passed above
            var val = Registry.GetValue(path, name, null);
            if (val == null) return null;
            try { return Convert.ToInt32(val); } catch { return null; }
        }

        [DllImport("powrprof.dll")]
        private static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

        [DllImport("powrprof.dll")]
        private static extern uint PowerReadFriendlyName(
            IntPtr RootPowerKey,
            IntPtr SchemeGuid,
            IntPtr SubGroupOfPowerSettingsGuid,
            IntPtr PowerSettingGuid,
            byte[] Buffer,
            ref uint BufferSize);

        [DllImport("powrprof.dll")]
        private static extern uint PowerSetActiveScheme(IntPtr UserRootPowerKey, IntPtr SchemeGuid);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr hMem);

        private static string TryGetActivePowerPlanName()
        {
            try
            {
                IntPtr guidPtr;
                var res = PowerGetActiveScheme(IntPtr.Zero, out guidPtr);
                if (res != 0 || guidPtr == IntPtr.Zero) return "Unknown";

                // friendly name buffer
                uint size = 0;
                PowerReadFriendlyName(IntPtr.Zero, guidPtr, IntPtr.Zero, IntPtr.Zero, null!, ref size);
                if (size == 0)
                {
                    LocalFree(guidPtr);
                    return "Unknown";
                }

                var buf = new byte[size];
                var res2 = PowerReadFriendlyName(IntPtr.Zero, guidPtr, IntPtr.Zero, IntPtr.Zero, buf, ref size);

                string name = (res2 == 0)
                    ? System.Text.Encoding.Unicode.GetString(buf).TrimEnd('\0')
                    : "Unknown";

                LocalFree(guidPtr);
                return string.IsNullOrWhiteSpace(name) ? "Unknown" : name;
            }
            catch
            {
                return "Unknown";
            }
        }

        private static (string GpuName, string DriverVersion, string DriverDate) TryGetGpuDriverInfo()
        {
            try
            {
                // WMI query
                using var searcher = new ManagementObjectSearcher("SELECT Name, DriverVersion, DriverDate FROM Win32_VideoController");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var name = (obj["Name"]?.ToString() ?? "").Trim();
                    var ver = (obj["DriverVersion"]?.ToString() ?? "").Trim();
                    var dateRaw = (obj["DriverDate"]?.ToString() ?? "").Trim(); // yyyymmddHHMMSS.xxxxxx+...

                    string date = "";
                    if (!string.IsNullOrWhiteSpace(dateRaw) && dateRaw.Length >= 8)
                        date = $"{dateRaw.Substring(0, 4)}-{dateRaw.Substring(4, 2)}-{dateRaw.Substring(6, 2)}";

                    if (!string.IsNullOrWhiteSpace(name))
                        return (name, ver, string.IsNullOrWhiteSpace(date) ? "Unknown" : date);
                }
            }
            catch { }
            return ("Unknown GPU", "Unknown", "Unknown");
        }

        private static bool IsAnyProcessRunning(params string[] names)
        {
            try
            {
                var set = new HashSet<string>(names.Select(x => x.ToLowerInvariant()));
                foreach (var p in Process.GetProcesses())
                {
                    try
                    {
                        var n = (p.ProcessName ?? "").ToLowerInvariant();
                        if (set.Contains(n)) return true;
                    }
                    catch { }
                }
            }
            catch { }
            return false;
        }
    }
}