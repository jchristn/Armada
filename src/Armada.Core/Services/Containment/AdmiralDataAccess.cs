namespace Armada.Core.Services.Containment
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Runtime.Versioning;
    using Armada.Core.Enums;
    using Armada.Core.Settings;

    /// <summary>
    /// Finds the parts of the Admiral's data that another account of the computer can read. It looks at permission bits. An
    /// access control list that grants more is not seen, and on Windows nothing is checked.
    /// </summary>
    public static class AdmiralDataAccess
    {
        private const UnixFileMode _Opens = UnixFileMode.GroupRead | UnixFileMode.OtherRead | UnixFileMode.GroupWrite | UnixFileMode.OtherWrite;
        private const UnixFileMode _Enters = UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

        /// <summary>
        /// Whether the permissions can be checked on this operating system.
        /// </summary>
        public static bool CanCheck => !OperatingSystem.IsWindows();

        /// <summary>
        /// The data directory, the settings file, the database file, the master key file and the folders of logs, docks and
        /// repositories, each only when another account can reach and read it. What lies in an open folder is not named again.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <returns>Open paths; empty when none is open or nothing can be checked.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public static List<string> FindOpen(ArmadaSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            List<string> open = new List<string>();
            if (OperatingSystem.IsWindows()) return open;
            List<string?> paths = new List<string?> { settings.DataDirectory, settings.EffectiveSettingsFilePath, settings.Vault.MasterKeyFile, settings.LogDirectory, settings.DocksDirectory, settings.ReposDirectory };
            if (settings.Database.Type == DatabaseTypeEnum.Sqlite) paths.Add(settings.DatabasePath);
            foreach (string path in paths.Where(p => !String.IsNullOrWhiteSpace(p)).Select(p => Path.GetFullPath(p!)).Distinct(StringComparer.Ordinal))
            {
                if (open.Any(o => path.StartsWith(o.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.Ordinal))) continue;
                if (IsOpen(path)) open.Add(path);
            }

            return open;
        }

        /// <summary>
        /// Whether another account can reach and read a path.
        /// </summary>
        /// <param name="path">File or folder.</param>
        /// <returns>True when it can, false when it cannot or nothing is there.</returns>
        /// <exception cref="ArgumentNullException">Thrown when path is null.</exception>
        [UnsupportedOSPlatform("windows")]
        public static bool IsOpen(string path)
        {
            ArgumentNullException.ThrowIfNull(path);
            bool folder = Directory.Exists(path);
            if (!folder && !File.Exists(path)) return false;
            try
            {
                if ((File.GetUnixFileMode(path) & (folder ? _Enters | _Opens : _Opens)) == 0) return false;
                for (DirectoryInfo? above = Directory.GetParent(path); above != null; above = above.Parent)
                    if ((File.GetUnixFileMode(above.FullName) & _Enters) == 0) return false;
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // What the Admiral itself cannot read is not its data to protect.
                return false;
            }
        }
    }
}
