using System;
using System.IO;
using System.IO.Compression;
using CS2PerformanceSystem.Helpers;

namespace CS2PerformanceSystem.Services
{
    public class SupportExportService
    {
        public string ExportSupportBundle(string outputZipPath)
        {
            Directory.CreateDirectory(Paths.AppDataDir);

            if (File.Exists(outputZipPath))
                File.Delete(outputZipPath);

            using var zip = ZipFile.Open(outputZipPath, ZipArchiveMode.Create);

            AddIfExists(zip, Paths.SettingsFile, "settings.json");
            AddIfExists(zip, Path.Combine(Paths.AppDataDir, "app.log"), "app.log");
            AddIfExists(zip, Paths.LicenseFile, "license.key"); // encrypted (ok)

            // optional: any extra files you want later
            return outputZipPath;
        }

        private static void AddIfExists(ZipArchive zip, string src, string entryName)
        {
            if (File.Exists(src))
                zip.CreateEntryFromFile(src, entryName);
        }
    }
}