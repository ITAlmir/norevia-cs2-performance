using System;
using System.IO;
using CS2PerformanceSystem.Helpers;

namespace CS2PerformanceSystem.Logging
{
    public static class AppLogger
    {
        private static readonly object _lock = new();

        public static void Info(string message) => Write("INFO", message);
        public static void Error(string message) => Write("ERROR", message);

        private static void Write(string level, string message)
        {
            try
            {
                Directory.CreateDirectory(Paths.AppDataDir);
                var file = Path.Combine(Paths.AppDataDir, "app.log");
                var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}{Environment.NewLine}";
                lock (_lock) File.AppendAllText(file, line);
            }
            catch { /* ignore */ }
        }
    }
}