namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.IO;

    /// <summary>
    /// macOS and Linux behavior: POSIX permissions (directories 0700, files 0600), no network path syntax, HOME as the
    /// home variable. Thread safe once configured.
    /// </summary>
    public abstract class UnixRuntimeLoginPlatform : RuntimeLoginPlatformBase
    {
        #region Private-Members

        private const UnixFileMode _DirectoryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        private const UnixFileMode _FileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        private const UnixFileMode _OthersMask = UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
            | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Always false: macOS and Linux have no network path syntax (a mounted share is a local path to the host).
        /// </summary>
        /// <param name="path">The path.</param>
        /// <returns>False.</returns>
        public override bool IsNetworkPath(string? path)
        {
            return false;
        }

        /// <summary>
        /// A warning when the directory's group or other permission bits are set, or null.
        /// </summary>
        /// <param name="path">An absolute directory.</param>
        /// <returns>The warning, or null.</returns>
        public override string? AccessWarning(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return null;
            if (OperatingSystem.IsWindows()) return null;
            UnixFileMode mode = File.GetUnixFileMode(path);
            if ((mode & _OthersMask) == 0) return null;
            return "Other users on this host can access the login directory '" + path + "' (mode " + Convert.ToString((int)mode, 8) + "). Run chmod 700 on it so only you can read the credentials.";
        }

        /// <summary>
        /// HOME set to the directory.
        /// </summary>
        /// <param name="directory">The directory.</param>
        /// <returns>The variables.</returns>
        public override Dictionary<string, string> HomeVariables(string directory)
        {
            return new Dictionary<string, string>(StringComparer.Ordinal) { ["HOME"] = directory };
        }

        #endregion

        #region Private-Methods

        /// <inheritdoc />
        protected override void CreateOwnerOnlyDirectory(string path)
        {
            if (!OperatingSystem.IsWindows())
            {
                Directory.CreateDirectory(path, _DirectoryMode);
                File.SetUnixFileMode(path, _DirectoryMode);
            }
            else
            {
                Directory.CreateDirectory(path);
            }
        }

        /// <inheritdoc />
        protected override FileStreamOptions PrivateFileOptions()
        {
            FileStreamOptions options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = _FileMode;
            return options;
        }

        /// <inheritdoc />
        protected override void RestrictFile(string path)
        {
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, _FileMode);
        }

        #endregion
    }
}
