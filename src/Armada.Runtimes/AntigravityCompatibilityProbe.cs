namespace Armada.Runtimes
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Capability check for an <c>agy</c> executable before a Google-account session. It never pins an exact version:
    /// it reads <c>agy --version</c> (recorded on the report for logs), refuses only below <see cref="MinimumVersion"/> or
    /// when a capability the login relies on is missing, and warns once for a version outside
    /// <see cref="KnownGoodVersions"/>. The isolation check runs <c>agy --gemini_dir &lt;empty temp dir&gt; models</c> with
    /// the login environment of <see cref="AntigravityLoginEnvironment"/>: a CLI that honors the profile directory and
    /// the file token store creates <c>&lt;dir&gt;/antigravity-cli</c> and reports that it is signed out (exit nonzero,
    /// no model list); a CLI that lists models reached a login outside the directory (the shared OS keyring). The
    /// result is cached per executable path and version, so the check runs once per version, not per launch. A timeout
    /// is not cached.
    /// </summary>
    public sealed class AntigravityCompatibilityProbe
    {
        #region Public-Members

        /// <summary>
        /// Oldest version allowed for Google-account logins (default 1.5.7, the oldest version whose isolation was
        /// verified). Must be numeric major.minor.patch.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null or empty.</exception>
        /// <exception cref="ArgumentException">The value is not a numeric version.</exception>
        public string MinimumVersion
        {
            get => _MinimumVersion;
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(MinimumVersion));
                if (TryParseVersion(value) == null) throw new ArgumentException("MinimumVersion must be a numeric version such as 1.5.7.", nameof(MinimumVersion));
                _MinimumVersion = value.Trim();
            }
        }

        /// <summary>
        /// Versions verified with Armada (default 1.5.7 and 1.5.18). Used only to suppress the unverified-version
        /// warning; a version outside the list still launches.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public List<string> KnownGoodVersions
        {
            get => _KnownGoodVersions;
            set => _KnownGoodVersions = value ?? throw new ArgumentNullException(nameof(KnownGoodVersions));
        }

        /// <summary>
        /// Time limit for each probe process (default 5 seconds, 1 to 120 seconds).
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 120 seconds.</exception>
        public TimeSpan ProbeTimeout
        {
            get => _ProbeTimeout;
            set
            {
                if (value < TimeSpan.FromSeconds(1) || value > TimeSpan.FromSeconds(120)) throw new ArgumentOutOfRangeException(nameof(ProbeTimeout), "ProbeTimeout must be between 1 and 120 seconds.");
                _ProbeTimeout = value;
            }
        }

        /// <summary>
        /// Most characters read from a probe's stdout or stderr.
        /// </summary>
        public const int MaxProbeOutputCharacters = 65536;

        #endregion

        #region Private-Members

        private string _MinimumVersion = "1.5.7";
        private List<string> _KnownGoodVersions = new List<string> { "1.5.7", "1.5.18" };
        private TimeSpan _ProbeTimeout = TimeSpan.FromSeconds(5);
        private readonly ConcurrentDictionary<string, AntigravityCompatibilityReport> _Cache = new ConcurrentDictionary<string, AntigravityCompatibilityReport>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, bool> _Warned = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Check an executable. Reads its version every call; for a Google-account login also runs the isolation check
        /// (cached per executable and version).
        /// </summary>
        /// <param name="executable">The <c>agy</c> executable (a path or a name on PATH).</param>
        /// <param name="environment">Environment for the probe processes, or null for this process's environment.</param>
        /// <param name="checkAccountIsolation">True for a Google-account login.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report; never null.</returns>
        /// <exception cref="ArgumentNullException">executable is null or empty.</exception>
        public async Task<AntigravityCompatibilityReport> CheckAsync(
            string executable,
            IReadOnlyDictionary<string, string?>? environment,
            bool checkAccountIsolation,
            CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(executable)) throw new ArgumentNullException(nameof(executable));

            AntigravityCompatibilityReport report = new AntigravityCompatibilityReport { Executable = executable };
            AntigravityProbeOutcome versionRun = await RunAsync(executable, new List<string> { "--version" }, environment, null, token).ConfigureAwait(false);
            string? version = versionRun.TimedOut || versionRun.ExitCode != 0 ? null : FirstLine(versionRun.Stdout);
            report.Version = String.IsNullOrWhiteSpace(version) ? null : version;

            if (!checkAccountIsolation) return ApplyWarning(report);

            System.Version? parsed = report.Version == null ? null : TryParseVersion(report.Version);
            System.Version minimum = TryParseVersion(_MinimumVersion)!;
            if (parsed != null && parsed < minimum) report.BelowMinimumVersion = true;

            string cacheKey = executable + "|" + (report.Version ?? "?");
            if (_Cache.TryGetValue(cacheKey, out AntigravityCompatibilityReport? cached))
            {
                report.IsolationChecked = true;
                report.MissingCapabilities.AddRange(cached.MissingCapabilities);
                return ApplyWarning(report);
            }

            bool cacheable = await CheckIsolationAsync(executable, environment, report, token).ConfigureAwait(false);
            report.IsolationChecked = true;
            if (cacheable)
            {
                AntigravityCompatibilityReport entry = new AntigravityCompatibilityReport { Executable = executable, Version = report.Version };
                entry.MissingCapabilities.AddRange(report.MissingCapabilities);
                _Cache[cacheKey] = entry;
            }

            return ApplyWarning(report);
        }

        /// <summary>
        /// Forget cached isolation results (for example after the executable was replaced in place).
        /// </summary>
        public void ClearCache()
        {
            _Cache.Clear();
        }

        /// <summary>
        /// Parse the numeric major.minor[.patch] at the start of a version string, or null.
        /// </summary>
        /// <param name="text">Version text such as 1.5.18.</param>
        /// <returns>The version, or null.</returns>
        public static System.Version? TryParseVersion(string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            string trimmed = text.Trim();
            int end = 0;
            while (end < trimmed.Length && (Char.IsDigit(trimmed[end]) || trimmed[end] == '.')) end++;
            string numeric = trimmed.Substring(0, end).Trim('.');
            string[] parts = numeric.Split('.');
            if (parts.Length < 2 || parts.Length > 4) return null;
            foreach (string part in parts)
                if (part.Length == 0 || !Int32.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int _)) return null;
            return System.Version.TryParse(numeric, out System.Version? value) ? value : null;
        }

        #endregion

        #region Private-Methods

        private AntigravityCompatibilityReport ApplyWarning(AntigravityCompatibilityReport report)
        {
            if (report.Version != null && _KnownGoodVersions.Contains(report.Version)) return report;
            report.Warning = report.Version == null
                ? "agy (" + report.Executable + ") did not report a version; it has not been verified with Armada."
                : "agy " + report.Version + " has not been verified with Armada.";
            report.WarningIsNew = _Warned.TryAdd(report.Executable + "|" + (report.Version ?? "?"), true);
            return report;
        }

        private async Task<bool> CheckIsolationAsync(string executable, IReadOnlyDictionary<string, string?>? environment, AntigravityCompatibilityReport report, CancellationToken token)
        {
            string directory = Path.Combine(Path.GetTempPath(), "armada", "agy-probe-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                AntigravityLoginPlan plan = AntigravityLoginEnvironment.Plan(RuntimeLoginModeEnum.ConfigDirectory, directory, null, null);
                List<string> args = new List<string>(plan.ExtraArguments);
                args.Add("models");
                AntigravityProbeOutcome run = await RunAsync(executable, args, environment, plan, token).ConfigureAwait(false);
                if (run.NotStarted)
                {
                    report.MissingCapabilities.Add("the executable could not be started");
                    return false;
                }

                if (run.TimedOut)
                {
                    report.MissingCapabilities.Add("the isolation check did not finish within " + ((int)_ProbeTimeout.TotalSeconds).ToString(CultureInfo.InvariantCulture) + " seconds");
                    return false;
                }

                if (!Directory.Exists(Path.Combine(directory, "antigravity-cli")))
                    report.MissingCapabilities.Add("the --gemini_dir profile directory is not honored (agy did not create <dir>/antigravity-cli)");
                if (run.ExitCode == 0)
                    report.MissingCapabilities.Add("the profile file token store is not used (an empty profile still found a signed-in account, most likely in the shared OS keyring)");
                return true;
            }
            finally
            {
                try { Directory.Delete(directory, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private async Task<AntigravityProbeOutcome> RunAsync(string executable, List<string> args, IReadOnlyDictionary<string, string?>? environment, AntigravityLoginPlan? plan, CancellationToken token)
        {
            ProcessStartInfo start = new ProcessStartInfo(executable)
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetTempPath()
            };
            if (environment != null)
            {
                start.Environment.Clear();
                foreach (KeyValuePair<string, string?> entry in environment) start.Environment[entry.Key] = entry.Value;
            }
            start.Environment[AntigravityLoginEnvironment.DisableAutoUpdateVariable] = "true";
            if (plan != null) plan.ApplyTo(start.Environment);
            foreach (string arg in args) start.ArgumentList.Add(arg);

            AntigravityProbeOutcome outcome = new AntigravityProbeOutcome();
            using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
            using (Process process = new Process { StartInfo = start })
            {
                timeout.CancelAfter(_ProbeTimeout);
                try
                {
                    process.Start();
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    outcome.ExitCode = -1;
                    outcome.NotStarted = true;
                    return outcome;
                }

                try
                {
                    process.StandardInput.Close();
                    Task<string> stdout = ReadBoundedAsync(process.StandardOutput, timeout.Token);
                    Task<string> stderr = ReadBoundedAsync(process.StandardError, timeout.Token);
                    await Task.WhenAll(stdout, stderr, process.WaitForExitAsync(timeout.Token)).ConfigureAwait(false);
                    outcome.Stdout = await stdout.ConfigureAwait(false);
                    outcome.Stderr = await stderr.ConfigureAwait(false);
                    outcome.ExitCode = process.ExitCode;
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    outcome.TimedOut = true;
                }
                finally
                {
                    if (!process.HasExited)
                    {
                        try { process.Kill(true); }
                        catch (InvalidOperationException) { }
                        await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
                    }
                }
            }

            return outcome;
        }

        private static async Task<string> ReadBoundedAsync(StreamReader reader, CancellationToken token)
        {
            char[] buffer = new char[1024];
            StringBuilder result = new StringBuilder();
            int count;
            while ((count = await reader.ReadAsync(buffer.AsMemory(), token).ConfigureAwait(false)) > 0)
            {
                if (result.Length < MaxProbeOutputCharacters) result.Append(buffer, 0, Math.Min(count, MaxProbeOutputCharacters - result.Length));
            }
            return result.ToString();
        }

        private static string FirstLine(string text)
        {
            string trimmed = text.Trim();
            int newline = trimmed.IndexOfAny(new char[] { '\r', '\n' });
            return (newline < 0 ? trimmed : trimmed.Substring(0, newline)).Trim();
        }

        #endregion
    }
}
