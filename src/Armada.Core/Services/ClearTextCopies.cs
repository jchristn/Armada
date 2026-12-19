namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Armada.Core.Hosting;
    using Armada.Core.Settings;

    /// <summary>
    /// The files on this machine that hold tokens and keys of a 1.x installation in the clear (AG-1.6): the backups taken
    /// before a migration and the copy of the old settings file. The upgrade report names them and <c>armada doctor</c>
    /// reports them while they exist. Stateless and thread safe.
    /// </summary>
    public static class ClearTextCopies
    {
        /// <summary>
        /// Comes after the name of the settings file in the copy an upgrade to 2.0 keeps of it.
        /// </summary>
        public const string SettingsCopyMarker = ".before-2.0-";

        /// <summary>
        /// Find the copies.
        /// </summary>
        /// <param name="settings">Settings, for the data directory and the settings file.</param>
        /// <returns>Full paths of folders and files, in order; empty when there are none.</returns>
        /// <exception cref="ArgumentNullException">The settings are missing.</exception>
        public static List<string> Find(ArmadaSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            List<string> found = new List<string>();
            string backups = Path.Combine(settings.DataDirectory, "backups");
            if (Directory.Exists(backups))
            {
                found.AddRange(Directory.GetDirectories(backups, SqliteUpgradeBackup.FolderPrefix + "*"));
                found.AddRange(Directory.GetDirectories(backups, MigrationBackupService.BackupFolderPrefix + "*").Where(IsFrom1x));
            }

            string settingsFile = Path.GetFullPath(settings.EffectiveSettingsFilePath);
            string? folder = Path.GetDirectoryName(settingsFile);
            if (folder != null && Directory.Exists(folder))
            {
                found.AddRange(Directory.GetFiles(folder, Path.GetFileName(settingsFile) + SettingsCopyMarker + "*"));
                found.AddRange(SettingsFileStore.ListBackups(settingsFile).Where(HoldsSecrets));
            }

            return found.OrderBy(path => path, StringComparer.Ordinal).ToList();
        }

        private static bool HoldsSecrets(string backup)
        {
            try
            {
                return SettingsSecretSlot.FindClear(File.ReadAllText(backup)).Count > 0;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static bool IsFrom1x(string folder)
        {
            // pre-migration-<stamp>-v<from>-to-v<to>
            string name = Path.GetFileName(folder);
            int start = name.IndexOf("-v", StringComparison.Ordinal);
            int end = start < 0 ? -1 : name.IndexOf("-to-v", start, StringComparison.Ordinal);
            return end > 0 && Int32.TryParse(name.Substring(start + 2, end - start - 2), out int from) && from <= MigrationBackupService.LastSchemaVersionBefore20;
        }
    }
}
