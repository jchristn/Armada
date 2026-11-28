namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Finds harness CLIs and resolves them for a direct process launch without a shell. On Windows it probes the
    /// configured extensions (.exe, .cmd, .bat, then the extensionless npm sh script) in the process PATH, then the
    /// persisted user and machine PATH and the npm global folder, and resolves an npm .cmd shim to <c>node</c> plus its
    /// JavaScript entry point so captain arguments never pass through cmd.exe; any other batch file is refused. On macOS
    /// and Linux it searches PATH for an executable file and launches commands unchanged. Used by every runtime and by
    /// the Harbor runtime detector. Thread safe for concurrent reads once configured.
    /// </summary>
    public class CliExecutableResolver
    {
        #region Public-Members

        /// <summary>
        /// Shared resolver configured for the current host.
        /// </summary>
        public static CliExecutableResolver Default { get; } = new CliExecutableResolver();

        /// <summary>
        /// Whether Windows rules apply (extension probing, persisted PATH, npm shim resolution). Default: true on Windows.
        /// Tests set it to exercise the Windows rules on any host.
        /// </summary>
        public bool WindowsRules { get; set; } = OperatingSystem.IsWindows();

        /// <summary>
        /// Extensions probed in order under Windows rules. Default ".exe", ".cmd", ".bat", then "" (the extensionless
        /// npm sh script is not a runnable executable on Windows, so it comes last). Null resets to the default.
        /// </summary>
        public List<string> WindowsExtensions
        {
            get => _WindowsExtensions;
            set => _WindowsExtensions = value != null ? new List<string>(value) : new List<string> { ".exe", ".cmd", ".bat", String.Empty };
        }

        /// <summary>
        /// Whether Windows rules also search the persisted user and machine PATH after the process PATH, so a CLI installed
        /// after the Admiral or Harbor started is still found. Default true.
        /// </summary>
        public bool IncludePersistedPath { get; set; } = true;

        /// <summary>
        /// Whether Windows rules also search the npm global folder (%APPDATA%\npm). Default true.
        /// </summary>
        public bool IncludeNpmGlobalDirectory { get; set; } = true;

        /// <summary>
        /// PATH to search instead of the process PATH, or null (default) for the process PATH.
        /// </summary>
        public string? SearchPath { get; set; } = null;

        /// <summary>
        /// Whether a batch file that is not an npm shim is refused when it was found by a PATH search. Default true. A batch
        /// file the captain names by explicit path is the operator's deliberate choice and is launched as given (as in
        /// 1.5.0); cmd.exe then parses its arguments, so prefer an .exe or JavaScript entry point.
        /// </summary>
        public bool RefuseNonShimBatchFiles { get; set; } = true;

        /// <summary>
        /// Command used to run a JavaScript entry point when no node.exe sits beside the shim. Default "node".
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null or empty.</exception>
        public string NodeCommand
        {
            get => _NodeCommand;
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(NodeCommand));
                _NodeCommand = value.Trim();
            }
        }

        #endregion

        #region Private-Members

        // The shim's real invocation: a %dp0%-rooted .exe or .js target immediately before the "%*" argument forwarder.
        // Anchoring on "%*" skips the "IF EXIST "%dp0%\node.exe"" probe modern npm shims emit first.
        private static readonly Regex _NpmShimTarget = new Regex("\"%~?dp0%?[\\\\/]?([^\"]+\\.(?:exe|js|cjs|mjs))\"\\s*%\\*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private List<string> _WindowsExtensions = new List<string> { ".exe", ".cmd", ".bat", String.Empty };
        private string _NodeCommand = "node";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Find a command by path or on the search path.
        /// </summary>
        /// <param name="command">Command name or path.</param>
        /// <returns>The full path of the executable file, or null when it is not found.</returns>
        public string? Find(string command)
        {
            if (String.IsNullOrWhiteSpace(command)) return null;
            List<string> extensions = WindowsRules ? _WindowsExtensions : new List<string> { String.Empty };

            if (Path.IsPathRooted(command) || command.IndexOf('/') >= 0 || command.IndexOf('\\') >= 0)
                return FindCandidate(command, extensions);

            foreach (string directory in SearchDirectories())
            {
                string? found;
                try { found = FindCandidate(Path.Combine(directory, command), extensions); }
                catch (ArgumentException) { continue; }
                if (found != null) return found;
            }

            return null;
        }

        /// <summary>
        /// Resolve a command for a direct launch. Under Windows rules a found npm .cmd shim is turned into its target (node
        /// plus the JavaScript entry, or the .exe it wraps); another batch file found on PATH is refused (see
        /// <see cref="RefuseNonShimBatchFiles"/>). Without Windows rules, or when the command is not found, the command is
        /// returned unchanged so the operating system reports a missing CLI as usual.
        /// </summary>
        /// <param name="command">Command name or path.</param>
        /// <returns>The resolved command.</returns>
        /// <exception cref="ArgumentNullException">command is null or empty.</exception>
        /// <exception cref="CliLauncherNotSupportedException">The command is a batch file that is not an npm shim, or the shim's
        /// target is missing.</exception>
        public ResolvedCliCommand ResolveForLaunch(string command)
        {
            if (String.IsNullOrWhiteSpace(command)) throw new ArgumentNullException(nameof(command));
            if (!WindowsRules) return new ResolvedCliCommand(command);

            string resolved = Find(command) ?? command;
            string extension = Path.GetExtension(resolved);
            if (!IsBatch(extension)) return new ResolvedCliCommand(resolved);
            if (!File.Exists(resolved)) return new ResolvedCliCommand(resolved);

            string? target = ShimTarget(File.ReadAllText(resolved));
            bool explicitPath = Path.IsPathRooted(command) || command.IndexOf('/') >= 0 || command.IndexOf('\\') >= 0;
            if (target == null && (explicitPath || !RefuseNonShimBatchFiles)) return new ResolvedCliCommand(resolved);
            if (target == null)
                throw new CliLauncherNotSupportedException(resolved, "'" + resolved + "' is a batch launcher that is not an npm shim. Armada does not run captain arguments through cmd.exe; set the captain's CLI to its .exe or JavaScript entry point.");

            string shimDirectory = Path.GetDirectoryName(Path.GetFullPath(resolved)) ?? String.Empty;
            string targetPath = Path.GetFullPath(Path.Combine(shimDirectory, target.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar)));
            if (!File.Exists(targetPath))
                throw new CliLauncherNotSupportedException(resolved, "The npm launcher '" + resolved + "' points at '" + targetPath + "', which does not exist. Reinstall the CLI.");

            if (!IsJavaScript(Path.GetExtension(targetPath))) return new ResolvedCliCommand(targetPath);

            string beside = Path.Combine(shimDirectory, "node.exe");
            string node = File.Exists(beside) ? beside : (Find(_NodeCommand) ?? _NodeCommand);
            ResolvedCliCommand result = new ResolvedCliCommand(node);
            result.PrefixArguments.Add(targetPath);
            return result;
        }

        /// <summary>
        /// The target an npm Windows shim forwards its arguments to, relative to the shim's folder.
        /// </summary>
        /// <param name="shimText">The shim's text.</param>
        /// <returns>The relative target (a .exe, .js, .cjs or .mjs file), or null when the text is not an npm shim.</returns>
        public static string? ShimTarget(string? shimText)
        {
            if (String.IsNullOrEmpty(shimText)) return null;
            Match match = _NpmShimTarget.Match(shimText);
            return match.Success ? match.Groups[1].Value : null;
        }

        #endregion

        #region Private-Methods

        private string? FindCandidate(string candidate, List<string> extensions)
        {
            foreach (string extension in extensions)
            {
                string full = candidate + extension;
                try
                {
                    if (!File.Exists(full) || Directory.Exists(full)) continue;
                    if (WindowsRules || OperatingSystem.IsWindows()) return Path.GetFullPath(full);
                    UnixFileMode mode = File.GetUnixFileMode(full);
                    if ((mode & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0) return Path.GetFullPath(full);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                {
                }
            }

            return null;
        }

        private List<string> SearchDirectories()
        {
            List<string> directories = new List<string>();
            HashSet<string> seen = new HashSet<string>(WindowsRules ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
            List<string?> sources = new List<string?> { SearchPath ?? Environment.GetEnvironmentVariable("PATH") };
            if (WindowsRules && SearchPath == null && IncludePersistedPath && OperatingSystem.IsWindows())
            {
                sources.Add(Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User));
                sources.Add(Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine));
            }

            char separator = WindowsRules ? ';' : Path.PathSeparator;
            foreach (string? source in sources)
            {
                if (String.IsNullOrEmpty(source)) continue;
                foreach (string entry in source.Split(separator, StringSplitOptions.RemoveEmptyEntries))
                {
                    string trimmed = entry.Trim().Trim('"');
                    if (trimmed.Length > 0 && seen.Add(trimmed)) directories.Add(trimmed);
                }
            }

            if (WindowsRules && SearchPath == null && IncludeNpmGlobalDirectory)
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                if (!String.IsNullOrEmpty(appData))
                {
                    string npm = Path.Combine(appData, "npm");
                    if (seen.Add(npm)) directories.Add(npm);
                }
            }

            return directories;
        }

        private static bool IsBatch(string extension)
        {
            return extension.Equals(".cmd", StringComparison.OrdinalIgnoreCase) || extension.Equals(".bat", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsJavaScript(string extension)
        {
            return extension.Equals(".js", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".cjs", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".mjs", StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
