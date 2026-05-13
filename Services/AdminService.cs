using System.Diagnostics;
using System.Security.Principal;
using System.Windows;

namespace CS2PerformanceSystem.Services
{
    public class AdminService
    {
        public bool IsRunningAsAdmin()
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }

        public void RestartAsAdmin()
        {
            var exe = Process.GetCurrentProcess().MainModule?.FileName;
            if (string.IsNullOrWhiteSpace(exe)) return;

            var psi = new ProcessStartInfo(exe)
            {
                UseShellExecute = true,
                Verb = "runas"
            };

            try
            {
                Process.Start(psi);

                // ✅ ključ: ugasi trenutnu instancu (i tray)
                System.Windows.Application.Current.Shutdown();
            }
            catch
            {
                // user cancelled UAC -> ništa
            }
        }
    }
}