namespace CS2PerformanceSystem.Models
{
    public class DiagnosticsInfo
    {
        public string AppVersion { get; set; } = "";
        public bool IsPrime { get; set; }
        public bool IsAdmin { get; set; }

        public string SteamPath { get; set; } = "";
        public int LocalConfigCount { get; set; }

        public string AppDataPath { get; set; } = "";
        public string LogFilePath { get; set; } = "";
        public string SettingsFilePath { get; set; } = "";
    }
}