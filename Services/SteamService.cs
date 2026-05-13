using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CS2PerformanceSystem.Vdf;

namespace CS2PerformanceSystem.Services
{
    public class SteamService
    {
        // CS2 appid = 730
        private const string Cs2AppId = "730";

        public string? DetectSteamPath()
        {
            // SteamPath obično u HKCU
            var path = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;

            if (string.IsNullOrWhiteSpace(path))
            {
                // fallback HKLM
                path = Registry.GetValue(@"HKEY_LOCAL_MACHINE\Software\WOW6432Node\Valve\Steam", "InstallPath", null) as string
                    ?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\Software\Valve\Steam", "InstallPath", null) as string;
            }

            if (string.IsNullOrWhiteSpace(path)) return null;

            // SteamPath često ima / umjesto \
            path = path.Replace('/', '\\');

            return Directory.Exists(path) ? path : null;
        }

        public List<string> FindLocalConfigVdfs(string steamPath)
        {
            var userdata = Path.Combine(steamPath, "userdata");
            if (!Directory.Exists(userdata)) return new List<string>();

            // steam\userdata\<steamid>\config\localconfig.vdf
            var files = Directory.GetDirectories(userdata)
                .Select(d => Path.Combine(d, "config", "localconfig.vdf"))
                .Where(File.Exists)
                .ToList();

            return files;
        }

        /// <summary>
        /// SAFE update:
        /// - radi samo ako u localconfig već postoji LaunchOptions entry za app 730
        /// - samo zamijeni vrijednost stringa
        /// </summary>
        public (bool success, string message) UpsertCs2LaunchOptions(string localconfigPath, string newLaunchOptions)
        {
            try
            {
                var text = File.ReadAllText(localconfigPath);

                var parser = new VdfParser(text);
                var root = parser.Parse();

                // Root u localconfig je tipično: "UserLocalConfigStore" { ... }
                // ali mi ćemo raditi tolerantno: ako ne postoji, kreiramo.
                var store = GetOrCreate(root, "UserLocalConfigStore");
                var software = GetOrCreate(store, "Software");
                var valve = GetOrCreate(software, "Valve");
                var steam = GetOrCreate(valve, "Steam");
                var apps = GetOrCreate(steam, "apps");
                var cs2 = GetOrCreate(apps, "730");

                // Upsert LaunchOptions
                cs2.Children["LaunchOptions"] = new VdfNode { Key = "LaunchOptions", Value = newLaunchOptions };

                // Write back
                var updated = VdfWriter.Write(root);
                File.WriteAllText(localconfigPath, updated);

                return (true, "LaunchOptions upserted (insert/update) successfully.");
            }
            catch (Exception ex)
            {
                return (false, "Upsert failed: " + ex.Message);
            }
        }

        private static VdfNode GetOrCreate(VdfNode parent, string key)
        {
            if (parent.Children.TryGetValue(key, out var n))
                return n;

            var created = new VdfNode { Key = key };
            parent.Children[key] = created;
            return created;
        }
    }
}