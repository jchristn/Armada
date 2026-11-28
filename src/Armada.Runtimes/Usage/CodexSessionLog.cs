namespace Armada.Runtimes.Usage
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Protocol;
    using Armada.Core.Services;

    /// <summary>
    /// The newest plan limits Codex recorded in a login's session logs (<c>&lt;dir&gt;/sessions/**/*.jsonl</c>, the newest
    /// <c>token_count</c> event with rate limits), used when the live <c>codex app-server</c> read fails. Reads only a
    /// bounded tail of the newest files, never follows reparse points, and never modifies the logs. A window whose reset
    /// already passed is reported as reset (0 percent). Thread safe.
    /// </summary>
    public static class CodexSessionLog
    {
        #region Public-Members

        /// <summary>
        /// Newest session files scanned. Default 10, clamped to 1..100.
        /// </summary>
        public static int FilesToScan
        {
            get => _FilesToScan;
            set => _FilesToScan = value < 1 ? 1 : (value > 100 ? 100 : value);
        }

        /// <summary>
        /// Bytes read from the end of each file. Default 2097152 (2 MiB), clamped to 4096..16777216.
        /// </summary>
        public static int TailBytes
        {
            get => _TailBytes;
            set => _TailBytes = value < 4096 ? 4096 : (value > 16777216 ? 16777216 : value);
        }

        #endregion

        #region Private-Members

        private static int _FilesToScan = 10;
        private static int _TailBytes = 2 * 1024 * 1024;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the newest recorded limits of a Codex login directory.
        /// </summary>
        /// <param name="directory">Resolved login directory (its CODEX_HOME).</param>
        /// <param name="nowUtc">Current UTC time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>An Ok result with windows from <see cref="UsageCaptureSourceEnum.SessionLog"/>, or null when none is recorded.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        public static async Task<UsageProbeResult?> ReadAsync(string directory, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            string sessions = Path.Combine(directory, "sessions");
            if (!Directory.Exists(sessions)) return null;
            List<FileInfo> files;
            try
            {
                EnumerationOptions options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
                files = new DirectoryInfo(sessions).EnumerateFiles("*.jsonl", options).OrderByDescending(file => file.LastWriteTimeUtc).Take(_FilesToScan).ToList();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }

            UsageProbeResult? newest = null;
            foreach (FileInfo file in files)
            {
                token.ThrowIfCancellationRequested();
                UsageProbeResult? found = await ReadFileAsync(file.FullName, nowUtc, token).ConfigureAwait(false);
                if (found != null && (newest == null || found.CapturedUtc > newest.CapturedUtc)) newest = found;
            }

            return newest;
        }

        #endregion

        #region Private-Methods

        private static async Task<UsageProbeResult?> ReadFileAsync(string path, DateTime nowUtc, CancellationToken token)
        {
            string text;
            try
            {
                using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                long start = Math.Max(0, stream.Length - _TailBytes);
                stream.Seek(start, SeekOrigin.Begin);
                byte[] buffer = new byte[stream.Length - start];
                await stream.ReadExactlyAsync(buffer, token).ConfigureAwait(false);
                text = Encoding.UTF8.GetString(buffer);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }

            string[] lines = text.Split('\n');
            for (int index = lines.Length - 1; index >= 0; index--)
            {
                string line = lines[index];
                if (!line.Contains("\"rate_limits\"", StringComparison.Ordinal)) continue;
                CodexSessionLogLine? parsed;
                try { parsed = JsonSerializer.Deserialize<CodexSessionLogLine>(line); }
                catch (JsonException) { continue; }
                CodexSessionRateLimits? limits = parsed?.Payload?.RateLimits;
                if (limits == null || String.IsNullOrWhiteSpace(parsed!.Timestamp)) continue;
                if (!DateTimeOffset.TryParse(parsed.Timestamp, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset observed)) continue;
                DateTime observedUtc = observed.UtcDateTime;
                CodexRateLimitSnapshot snapshot = new CodexRateLimitSnapshot
                {
                    LimitId = limits.LimitId,
                    LimitName = limits.LimitName,
                    PlanType = limits.PlanType,
                    Primary = Window(limits.Primary, observedUtc, nowUtc),
                    Secondary = Window(limits.Secondary, observedUtc, nowUtc)
                };
                UsageProbeResult result = CodexRateLimitUsage.ToResult(new CodexRateLimitsReadResponse { RateLimits = snapshot }, observedUtc);
                if (result.Status != UsageSnapshotStatusEnum.Ok || result.Windows.Count == 0) continue;
                result.Source = UsageCaptureSourceEnum.SessionLog;
                result.CapturedUtc = observedUtc;
                return result;
            }

            return null;
        }

        private static CodexRateLimitWindow? Window(CodexSessionRateLimitWindow? window, DateTime observedUtc, DateTime nowUtc)
        {
            if (window == null || !window.UsedPercent.HasValue) return null;
            long? resetsAt = window.ResetsAt;
            if (!resetsAt.HasValue && window.ResetsInSeconds.HasValue)
                resetsAt = new DateTimeOffset(observedUtc).ToUnixTimeSeconds() + window.ResetsInSeconds.Value;
            double used = window.UsedPercent.Value;
            if (resetsAt.HasValue && (resetsAt.Value < 0 || resetsAt.Value > 253402300799L)) return null;
            if (resetsAt.HasValue && DateTimeOffset.FromUnixTimeSeconds(resetsAt.Value).UtcDateTime <= nowUtc)
            {
                // The recorded window has reset since Codex wrote it.
                used = 0;
                resetsAt = null;
            }

            return new CodexRateLimitWindow { UsedPercent = used, WindowDurationMins = window.WindowMinutes, ResetsAt = resetsAt };
        }

        #endregion
    }
}
