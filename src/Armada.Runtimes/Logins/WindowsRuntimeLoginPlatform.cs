namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Runtime.Versioning;
    using System.Security.AccessControl;
    using System.Security.Principal;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;

    /// <summary>
    /// Windows: case-insensitive paths, %VAR% expansion, UNC paths rejected as network paths, \\?\ for long paths in this
    /// process's own I/O, HOME and USERPROFILE as home variables, and owner-only access through an explicit ACL that grants
    /// only the current user full control with inheritance from the parent disabled. Path rules are plain string logic, so
    /// they can be tested on any host; the ACL calls run only on Windows. Thread safe once configured.
    /// </summary>
    public class WindowsRuntimeLoginPlatform : RuntimeLoginPlatformBase
    {
        #region Public-Members

        /// <inheritdoc />
        public override HostPlatformEnum Platform => HostPlatformEnum.Windows;

        /// <summary>
        /// Case-insensitive, as NTFS and ReFS compare names by default.
        /// </summary>
        public override StringComparison PathComparison => StringComparison.OrdinalIgnoreCase;

        /// <summary>
        /// Path length at which this process's own I/O uses the \\?\ prefix. Default 260 (MAX_PATH), minimum 1.
        /// </summary>
        public int LongPathThreshold
        {
            get => _LongPathThreshold;
            set => _LongPathThreshold = value < 1 ? 1 : value;
        }

        #endregion

        #region Private-Members

        private const string _LongPrefix = "\\\\?\\";
        private const string _LongUncPrefix = "\\\\?\\UNC\\";
        private static readonly Regex _PercentVariable = new Regex("%(?<n>[A-Za-z_][A-Za-z0-9_()]*)%", RegexOptions.CultureInvariant);
        private int _LongPathThreshold = 260;

        // Well-known identities that may hold access to a login directory without a warning: LocalSystem and the local
        // Administrators group (both can take ownership of any file anyway).
        private static readonly HashSet<string> _TrustedSids = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "S-1-5-18", "S-1-5-32-544" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// A UNC path (\\server\share or //server/share) or a \\?\UNC\ path.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <returns>True for a network path.</returns>
        public override bool IsNetworkPath(string? path)
        {
            if (String.IsNullOrWhiteSpace(path)) return false;
            string trimmed = path.Trim();
            if (trimmed.StartsWith(_LongUncPrefix, StringComparison.OrdinalIgnoreCase)) return true;
            if (trimmed.StartsWith(_LongPrefix, StringComparison.Ordinal) || trimmed.StartsWith("\\\\.\\", StringComparison.Ordinal)) return false;
            return trimmed.StartsWith("\\\\", StringComparison.Ordinal) || trimmed.StartsWith("//", StringComparison.Ordinal);
        }

        /// <summary>
        /// The path with the \\?\ prefix when it is at least <see cref="LongPathThreshold"/> characters long.
        /// </summary>
        /// <param name="path">An absolute path.</param>
        /// <returns>The I/O path.</returns>
        /// <exception cref="ArgumentNullException">path is null or empty.</exception>
        public override string ToIoPath(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            if (path.StartsWith(_LongPrefix, StringComparison.Ordinal)) return path;
            if (path.Length < _LongPathThreshold) return path;
            return _LongPrefix + path.Replace('/', '\\');
        }

        /// <summary>
        /// A warning when the directory's ACL grants access to anyone other than the current user, LocalSystem or the
        /// local Administrators group, or null. Null on a non-Windows host.
        /// </summary>
        /// <param name="path">An absolute directory.</param>
        /// <returns>The warning, or null.</returns>
        public override string? AccessWarning(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return null;
            if (!OperatingSystem.IsWindows()) return null;
            return WindowsAccessWarning(path);
        }

        /// <summary>
        /// HOME and USERPROFILE set to the directory (Windows CLIs read either).
        /// </summary>
        /// <param name="directory">The directory.</param>
        /// <returns>The variables.</returns>
        public override Dictionary<string, string> HomeVariables(string directory)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["HOME"] = directory,
                ["USERPROFILE"] = directory
            };
        }

        #endregion

        #region Private-Methods

        /// <inheritdoc />
        protected override string ExpandPlatformVariables(string path)
        {
            return _PercentVariable.Replace(path, m => LookupVariable(m.Groups["n"].Value) ?? m.Value);
        }

        /// <inheritdoc />
        protected override bool IsAbsolute(string path)
        {
            string plain = StripLongPathPrefix(path);
            if (plain.Length >= 3 && Char.IsLetter(plain[0]) && plain[1] == ':' && (plain[2] == '\\' || plain[2] == '/')) return true;
            return IsNetworkPath(plain);
        }

        /// <inheritdoc />
        protected override string StripLongPathPrefix(string path)
        {
            if (path.StartsWith(_LongUncPrefix, StringComparison.OrdinalIgnoreCase)) return "\\\\" + path.Substring(_LongUncPrefix.Length);
            if (path.StartsWith(_LongPrefix, StringComparison.Ordinal)) return path.Substring(_LongPrefix.Length);
            return path;
        }

        /// <inheritdoc />
        protected override void CreateOwnerOnlyDirectory(string path)
        {
            Directory.CreateDirectory(ToIoPath(path));
            if (OperatingSystem.IsWindows()) RestrictDirectoryToCurrentUser(ToIoPath(path));
        }

        /// <inheritdoc />
        protected override FileStreamOptions PrivateFileOptions()
        {
            return new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        }

        /// <inheritdoc />
        protected override void RestrictFile(string path)
        {
            if (OperatingSystem.IsWindows()) RestrictFileToCurrentUser(ToIoPath(path));
        }

        [SupportedOSPlatform("windows")]
        private static SecurityIdentifier CurrentUser()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                return identity.User ?? throw new UnauthorizedAccessException("The current Windows user has no security identifier; cannot restrict the login directory.");
            }
        }

        [SupportedOSPlatform("windows")]
        private static void RestrictDirectoryToCurrentUser(string path)
        {
            SecurityIdentifier user = CurrentUser();
            DirectorySecurity security = new DirectorySecurity();
            security.SetAccessRuleProtection(true, false);
            security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(path).SetAccessControl(security);
        }

        [SupportedOSPlatform("windows")]
        private static void RestrictFileToCurrentUser(string path)
        {
            SecurityIdentifier user = CurrentUser();
            FileSecurity security = new FileSecurity();
            security.SetAccessRuleProtection(true, false);
            security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl, AccessControlType.Allow));
            new FileInfo(path).SetAccessControl(security);
        }

        [SupportedOSPlatform("windows")]
        private static string? WindowsAccessWarning(string path)
        {
            SecurityIdentifier user = CurrentUser();
            DirectorySecurity security = new DirectoryInfo(path).GetAccessControl();
            AuthorizationRuleCollection rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier));
            List<string> others = new List<string>();
            foreach (AuthorizationRule rule in rules)
            {
                if (!(rule is FileSystemAccessRule access) || access.AccessControlType != AccessControlType.Allow) continue;
                string sid = access.IdentityReference.Value;
                if (String.Equals(sid, user.Value, StringComparison.OrdinalIgnoreCase) || _TrustedSids.Contains(sid)) continue;
                if (!others.Contains(sid)) others.Add(sid);
            }

            if (others.Count == 0) return null;
            return "Other accounts on this host can access the login directory '" + path + "' (" + String.Join(", ", others) + "). Remove their access so only you can read the credentials.";
        }

        #endregion
    }
}
