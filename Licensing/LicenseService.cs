using System.IO;
using CS2PerformanceSystem.Helpers;

namespace CS2PerformanceSystem.Licensing
{
    public class LicenseService
    {
        public string? GetStoredKey()
        {
            if (!File.Exists(Paths.LicenseFile)) return null;

            var encrypted = File.ReadAllText(Paths.LicenseFile);
            var decrypted = EncryptionHelper.Unprotect(encrypted);

            return string.IsNullOrWhiteSpace(decrypted) ? null : decrypted;
        }

        public bool HasPrime()
        {
            var key = GetStoredKey();
            return key != null && LicenseValidator.IsValid(key);
        }

        public void StoreKey(string key)
        {
            Directory.CreateDirectory(Paths.AppDataDir);
            var encrypted = EncryptionHelper.Protect(key.Trim());
            File.WriteAllText(Paths.LicenseFile, encrypted);
        }

        public void RemoveKey()
        {
            if (File.Exists(Paths.LicenseFile))
                File.Delete(Paths.LicenseFile);
        }
    }
}