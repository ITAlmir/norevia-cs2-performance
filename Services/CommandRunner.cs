using System.Diagnostics;
using System.Text;

namespace CS2PerformanceSystem.Services
{
    public class CommandRunner
    {
        public (int exitCode, string output) Run(string fileName, string arguments)
        {
            var psi = new ProcessStartInfo(fileName, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var p = new Process { StartInfo = psi };
            var sb = new StringBuilder();

            p.Start();
            sb.AppendLine(p.StandardOutput.ReadToEnd());
            sb.AppendLine(p.StandardError.ReadToEnd());
            p.WaitForExit();

            return (p.ExitCode, sb.ToString().Trim());
        }
    }
}