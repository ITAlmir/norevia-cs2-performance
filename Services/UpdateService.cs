using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS2PerformanceSystem.Services
{
    public class UpdateService
    {
        private readonly string _manifestUrl;

        public UpdateService(string manifestUrl)
        {
            _manifestUrl = manifestUrl;
        }

        public async Task<UpdateInfo?> CheckAsync(Version current)
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
                var json = await http.GetStringAsync(_manifestUrl);

                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                var latestStr = root.GetProperty("latestVersion").GetString();
                if (!Version.TryParse(latestStr, out var latest))
                    return null;

                if (latest <= current)
                    return null;

                var downloadPage =
                    root.TryGetProperty("downloadPage", out var p) ? p.GetString() ?? "" : "";

                var notes =
                    root.TryGetProperty("notes", out var n) ? n.GetString() : null;

                return new UpdateInfo(current, latest, downloadPage, notes);
            }
            catch
            {
                return null;
            }
        }
    }

    public record UpdateInfo(Version Current, Version Latest, string DownloadPage, string? Notes);
}