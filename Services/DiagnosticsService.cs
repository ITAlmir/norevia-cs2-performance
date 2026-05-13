using System.Reflection;
using CS2PerformanceSystem.Helpers;
using CS2PerformanceSystem.Models;

namespace CS2PerformanceSystem.Services
{
    public class DiagnosticsService
    {
        private readonly SteamService steam;
        private readonly AdminService admin;

        public DiagnosticsService(SteamService steam, AdminService admin)
        {
            this.steam = steam;
            this.admin = admin;
        }

        public DiagnosticsInfo Build(bool isPrime)
        {
            var steamPath = steam.DetectSteamPath();
            var localConfigs = steamPath != null ? steam.FindLocalConfigVdfs(steamPath) : new();

            var v = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";

            return new DiagnosticsInfo
            {
                AppVersion = v,
                IsPrime = isPrime,
                IsAdmin = admin.IsRunningAsAdmin(),
                SteamPath = steamPath ?? "Not detected",
                LocalConfigCount = localConfigs.Count,
                AppDataPath = Paths.AppDataDir,
                SettingsFilePath = Paths.SettingsFile,
                LogFilePath = System.IO.Path.Combine(Paths.AppDataDir, "app.log"),
            };
        }
    }
}