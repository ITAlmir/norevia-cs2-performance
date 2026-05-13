using System.IO;
using System.Text.Json;
using CS2PerformanceSystem.Helpers;
using CS2PerformanceSystem.Models;

namespace CS2PerformanceSystem.Services
{
    public class SettingsService
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true
        };

        public AppSettings Load()
        {
            Directory.CreateDirectory(Paths.AppDataDir);

            if (!File.Exists(Paths.SettingsFile))
                return new AppSettings();

            var json = File.ReadAllText(Paths.SettingsFile);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOpts) ?? new AppSettings();
        }

        public void Save(AppSettings settings)
        {
            Directory.CreateDirectory(Paths.AppDataDir);
            var json = JsonSerializer.Serialize(settings, JsonOpts);
            File.WriteAllText(Paths.SettingsFile, json);
        }
    }
}