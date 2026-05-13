using System.IO;

namespace CS2PerformanceSystem.Services
{
    public class BackupService
    {
        public string CreateBackup(string filePath)
        {
            var backupPath = filePath + ".bak";

            // Ne overwrite original backup
            if (!File.Exists(backupPath))
                File.Copy(filePath, backupPath, false);

            return backupPath;
        }

        public bool RestoreBackup(string filePath)
        {
            var backupPath = filePath + ".bak";

            if (!File.Exists(backupPath))
                return false;

            File.Copy(backupPath, filePath, true);
            return true;
        }

        public bool BackupExists(string filePath)
            => File.Exists(filePath + ".bak");
    }
}