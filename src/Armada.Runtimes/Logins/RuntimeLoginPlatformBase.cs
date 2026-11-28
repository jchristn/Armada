namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;

    /// <summary>
    /// Shared behavior of the per-OS login platforms: path expansion and resolution, link checks, atomic private writes and
    /// bounded private reads. Each OS supplies its case rules, network path test, home variables and owner-only access.
    /// Thread safe once configured.
    /// </summary>
    public abstract class RuntimeLoginPlatformBase : IRuntimeLoginPlatform
    {
        #region Public-Members

        /// <inheritdoc />
        public abstract HostPlatformEnum Platform { get; }

        /// <summary>
        /// The host user's home directory. Defaults to the user profile folder; tests and embedded hosts may override it.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null or empty.</exception>
        public string HomeDirectory
        {
            get => _HomeDirectory ?? DefaultHomeDirectory();
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(HomeDirectory));
                _HomeDirectory = value;
            }
        }

        /// <summary>
        /// Folder for managed login directories. Default <c>&lt;home&gt;/.armada/logins</c>; null resets to the default.
        /// </summary>
        public string ManagedRoot
        {
            get => _ManagedRoot ?? Path.Combine(HomeDirectory, ".armada", "logins");
            set => _ManagedRoot = String.IsNullOrWhiteSpace(value) ? null : value;
        }

        /// <inheritdoc />
        public abstract StringComparison PathComparison { get; }

        /// <summary>
        /// Whether network paths are accepted as login directories. Default false: credentials on a share are readable by
        /// whoever controls the share.
        /// </summary>
        public bool AllowNetworkPaths { get; set; } = false;

        /// <summary>
        /// Exact paths that may be symbolic links without failing <see cref="EnsureNoLinks"/>, such as the OS-managed /var,
        /// /tmp and /etc links on macOS. Null resets to the platform default.
        /// </summary>
        public List<string> TrustedLinkPaths
        {
            get => _TrustedLinkPaths;
            set => _TrustedLinkPaths = value != null ? new List<string>(value) : DefaultTrustedLinkPaths();
        }

        /// <summary>
        /// Reads an environment variable for expansion. Defaults to the process environment; tests replace it.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Func<string, string?> EnvironmentLookup
        {
            get => _EnvironmentLookup;
            set => _EnvironmentLookup = value ?? throw new ArgumentNullException(nameof(EnvironmentLookup));
        }

        #endregion

        #region Private-Members

        private static readonly Regex _UnixVariable = new Regex("\\$\\{(?<n>[A-Za-z_][A-Za-z0-9_]*)\\}|\\$(?<n>[A-Za-z_][A-Za-z0-9_]*)", RegexOptions.CultureInvariant);
        private static readonly UTF8Encoding _Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        private string? _HomeDirectory = null;
        private string? _ManagedRoot = null;
        private List<string> _TrustedLinkPaths;
        private Func<string, string?> _EnvironmentLookup = Environment.GetEnvironmentVariable;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with the platform's default trusted links.
        /// </summary>
        protected RuntimeLoginPlatformBase()
        {
            _TrustedLinkPaths = DefaultTrustedLinkPaths();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public virtual string ExpandPath(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            string expanded = path.Trim();
            if (expanded == "~")
            {
                expanded = HomeDirectory;
            }
            else if (expanded.StartsWith("~/", StringComparison.Ordinal) || expanded.StartsWith("~\\", StringComparison.Ordinal))
            {
                expanded = Path.Combine(HomeDirectory, expanded.Substring(2));
            }

            expanded = _UnixVariable.Replace(expanded, m => LookupVariable(m.Groups["n"].Value) ?? m.Value);
            return ExpandPlatformVariables(expanded);
        }

        /// <inheritdoc />
        public virtual string ResolveDirectory(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            string expanded = ExpandPath(path);
            if (IsNetworkPath(expanded) && !AllowNetworkPaths)
                throw new ArgumentException("The login directory '" + expanded + "' is a network path. Keep login directories on a local disk of the login's host.", nameof(path));
            if (!IsAbsolute(expanded))
                throw new ArgumentException("The login directory '" + expanded + "' is not an absolute path on this host.", nameof(path));

            string full;
            try
            {
                full = Path.GetFullPath(StripLongPathPrefix(expanded));
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException || ex is System.Security.SecurityException)
            {
                throw new ArgumentException("The login directory '" + expanded + "' is not a valid path on this host.", nameof(path), ex);
            }

            return TrimTrailingSeparators(full);
        }

        /// <inheritdoc />
        public bool PathsEqual(string? first, string? second)
        {
            if (String.IsNullOrWhiteSpace(first) || String.IsNullOrWhiteSpace(second)) return false;
            return String.Equals(TrimTrailingSeparators(StripLongPathPrefix(first.Trim())), TrimTrailingSeparators(StripLongPathPrefix(second.Trim())), PathComparison);
        }

        /// <inheritdoc />
        public abstract bool IsNetworkPath(string? path);

        /// <inheritdoc />
        public virtual string ToIoPath(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            return path;
        }

        /// <inheritdoc />
        public void EnsureNoLinks(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            string? current = Path.GetFullPath(path);
            while (current != null)
            {
                if (!IsTrustedLink(current))
                {
                    if (File.Exists(current) || Directory.Exists(current))
                    {
                        if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                            throw new IOException("The login path '" + path + "' passes through a symbolic link or reparse point at '" + current + "'. Use a real directory.");
                    }
                    else if (new FileInfo(current).LinkTarget != null)
                    {
                        throw new IOException("The login path '" + path + "' passes through a broken symbolic link at '" + current + "'.");
                    }
                }

                current = Path.GetDirectoryName(current);
            }
        }

        /// <inheritdoc />
        public void CreatePrivateDirectory(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            EnsureNoLinks(path);
            if (Directory.Exists(path)) return;
            CreateOwnerOnlyDirectory(path);
            EnsureNoLinks(path);
        }

        /// <inheritdoc />
        public void EnsureLoginDirectoryAllowed(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            string full = Path.GetFullPath(ToIoPath(path));
            EnsureNoLinks(full);
            if (Directory.Exists(full)) return;
            if (IsUnder(full, HomeDirectory) || IsUnder(full, ManagedRoot)) return;
            throw new ArgumentException("The login directory '" + path + "' does not exist and is outside the home directory and the managed login folder of this host. Create it first, or choose a folder under '" + HomeDirectory + "'.", nameof(path));
        }

        /// <inheritdoc />
        public void CreateLoginDirectory(string path)
        {
            EnsureLoginDirectoryAllowed(path);
            CreatePrivateDirectory(path);
        }

        /// <inheritdoc />
        public void WritePrivateFile(string path, string contents)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            if (contents == null) throw new ArgumentNullException(nameof(contents));
            string full = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(full) ?? throw new IOException("The file '" + path + "' has no parent directory.");
            CreatePrivateDirectory(directory);
            EnsureNoLinks(full);

            string temporary = full + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (FileStream stream = new FileStream(temporary, PrivateFileOptions()))
                {
                    byte[] bytes = _Utf8.GetBytes(contents);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                RestrictFile(temporary);
                File.Move(temporary, full, true);
            }
            finally
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        /// <inheritdoc />
        public string ReadPrivateFile(string path, int maxBytes)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            string full = Path.GetFullPath(path);
            if (!File.Exists(full)) throw new FileNotFoundException("The file '" + full + "' does not exist.", full);
            EnsureNoLinks(full);
            using (FileStream stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length > maxBytes) throw new InvalidDataException("The file '" + full + "' is larger than " + maxBytes + " bytes.");
                using (StreamReader reader = new StreamReader(stream, _Utf8))
                {
                    return reader.ReadToEnd();
                }
            }
        }

        /// <inheritdoc />
        public abstract string? AccessWarning(string path);

        /// <inheritdoc />
        public abstract Dictionary<string, string> HomeVariables(string directory);

        #endregion

        #region Private-Methods

        /// <summary>
        /// Expand platform-specific variable syntax after ~ and $VAR expansion. The default does nothing.
        /// </summary>
        /// <param name="path">The partly expanded path.</param>
        /// <returns>The expanded path.</returns>
        protected virtual string ExpandPlatformVariables(string path)
        {
            return path;
        }

        /// <summary>
        /// Whether a path is absolute on this host.
        /// </summary>
        /// <param name="path">The expanded path.</param>
        /// <returns>True when absolute.</returns>
        protected virtual bool IsAbsolute(string path)
        {
            return Path.IsPathFullyQualified(path);
        }

        /// <summary>
        /// Remove a long path prefix, if the platform has one. The default returns the path unchanged.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <returns>The plain path.</returns>
        protected virtual string StripLongPathPrefix(string path)
        {
            return path;
        }

        /// <summary>
        /// The trusted links for this platform. The default trusts none.
        /// </summary>
        /// <returns>Exact paths.</returns>
        protected virtual List<string> DefaultTrustedLinkPaths()
        {
            return new List<string>();
        }

        /// <summary>
        /// Create a directory (and missing parents) with owner-only access.
        /// </summary>
        /// <param name="path">The directory.</param>
        protected abstract void CreateOwnerOnlyDirectory(string path);

        /// <summary>
        /// Options for creating a private file (owner-only where the platform sets it at creation).
        /// </summary>
        /// <returns>The options.</returns>
        protected abstract FileStreamOptions PrivateFileOptions();

        /// <summary>
        /// Restrict an existing file to the current user, where the platform does not do so at creation.
        /// </summary>
        /// <param name="path">The file.</param>
        protected abstract void RestrictFile(string path);

        /// <summary>
        /// Read a variable for expansion, falling back to the configured home for HOME and USERPROFILE.
        /// </summary>
        /// <param name="name">Variable name.</param>
        /// <returns>The value, or null.</returns>
        protected string? LookupVariable(string name)
        {
            string? value = _EnvironmentLookup(name);
            if (!String.IsNullOrEmpty(value)) return value;
            if (String.Equals(name, "HOME", StringComparison.OrdinalIgnoreCase) || String.Equals(name, "USERPROFILE", StringComparison.OrdinalIgnoreCase))
                return HomeDirectory;
            return null;
        }

        private bool IsUnder(string path, string root)
        {
            if (String.IsNullOrWhiteSpace(root)) return false;
            string parent;
            try
            {
                parent = TrimTrailingSeparators(Path.GetFullPath(ToIoPath(root)));
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                return false;
            }

            string child = TrimTrailingSeparators(path);
            if (String.Equals(child, parent, PathComparison)) return true;
            string prefix = parent.EndsWith(Path.DirectorySeparatorChar) ? parent : parent + Path.DirectorySeparatorChar;
            return child.StartsWith(prefix, PathComparison);
        }

        private bool IsTrustedLink(string path)
        {
            foreach (string trusted in _TrustedLinkPaths)
                if (String.Equals(TrimTrailingSeparators(trusted), TrimTrailingSeparators(path), PathComparison)) return true;
            return false;
        }

        private static string TrimTrailingSeparators(string path)
        {
            string root = Path.GetPathRoot(path) ?? String.Empty;
            string trimmed = path;
            while (trimmed.Length > root.Length && trimmed.Length > 1 && (trimmed.EndsWith("/", StringComparison.Ordinal) || trimmed.EndsWith("\\", StringComparison.Ordinal)))
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            return trimmed;
        }

        private static string DefaultHomeDirectory()
        {
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!String.IsNullOrEmpty(profile)) return profile;
            return Environment.GetEnvironmentVariable("HOME") ?? Path.GetTempPath();
        }

        #endregion
    }
}
