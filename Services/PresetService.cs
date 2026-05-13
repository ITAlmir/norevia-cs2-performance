using System.IO;
using System.Text.Json;
using CS2PerformanceSystem.Models;

namespace CS2PerformanceSystem.Services
{
    public class PresetService
    {
        private static readonly JsonSerializerOptions Opts = new() { WriteIndented = true };

        public void Export(string filePath, AppSettings settings)
        {
            var json = JsonSerializer.Serialize(settings, Opts);
            File.WriteAllText(filePath, json);
        }

        public AppSettings Import(string filePath)
        {
            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<AppSettings>(json, Opts) ?? new AppSettings();
        }
    }
}