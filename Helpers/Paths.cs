using System;
using System.IO;

namespace CS2PerformanceSystem.Helpers
{
    public static class Paths
    {
        public static string AppDataDir =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CS2PerformanceSystem");

        public static string SettingsFile =>
            Path.Combine(AppDataDir, "settings.json");

        public static string LicenseFile =>
    Path.Combine(AppDataDir, "license.key");
    }
}