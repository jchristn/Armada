namespace Armada.Tui.Screens.Build
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Shared text for runtime logins (ML-8.4): status labels with a text marker (never color alone), host labels,
    /// the harness list, and the five-hour and weekly usage bars drawn with <c>#</c> and <c>-</c> so they read in a
    /// monochrome terminal.
    /// </summary>
    public static class RuntimeLoginText
    {
        #region Public-Members

        /// <summary>
        /// Harnesses a login can be created for, in the dashboard's order.
        /// </summary>
        public static readonly AgentRuntimeEnum[] Harnesses = new AgentRuntimeEnum[]
        {
            AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Antigravity,
            AgentRuntimeEnum.Cursor, AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi, AgentRuntimeEnum.Mux
        };

        /// <summary>
        /// Cells in a usage bar.
        /// </summary>
        public const int BarCells = 5;

        /// <summary>
        /// Minutes in the five-hour window.
        /// </summary>
        public const int FiveHourMinutes = 300;

        /// <summary>
        /// Minutes in the weekly window.
        /// </summary>
        public const int WeeklyMinutes = 10080;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Severity of a login status.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>Severity.</returns>
        public static StatusSeverityEnum Severity(RuntimeLoginStatusEnum status)
        {
            switch (status)
            {
                case RuntimeLoginStatusEnum.SignedIn: return StatusSeverityEnum.Success;
                case RuntimeLoginStatusEnum.SignedOut:
                case RuntimeLoginStatusEnum.Expired: return StatusSeverityEnum.Warning;
                case RuntimeLoginStatusEnum.Unreachable:
                case RuntimeLoginStatusEnum.Error: return StatusSeverityEnum.Error;
                default: return StatusSeverityEnum.Info;
            }
        }

        /// <summary>
        /// English status words.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>Words.</returns>
        public static string StatusWords(RuntimeLoginStatusEnum status)
        {
            switch (status)
            {
                case RuntimeLoginStatusEnum.SignedIn: return "Signed in";
                case RuntimeLoginStatusEnum.SignedOut: return "Signed out";
                case RuntimeLoginStatusEnum.Expired: return "Expired";
                case RuntimeLoginStatusEnum.Unreachable: return "Host unreachable";
                case RuntimeLoginStatusEnum.Error: return "Check failed";
                default: return "Not verified";
            }
        }

        /// <summary>
        /// Status cell: the text marker and the status words; an inactive (drained) login reads "Drained" because no new
        /// mission starts on it whatever its sign-in state.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="translate">Translator for the English words.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Status(RuntimeLogin login, Func<string, string> translate)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            if (translate == null) throw new ArgumentNullException(nameof(translate));
            if (!login.Active) return StatusBadge.Marker(StatusSeverityEnum.Warning) + " " + translate("Drained");
            return StatusBadge.Marker(Severity(login.Status)) + " " + translate(StatusWords(login.Status));
        }

        /// <summary>
        /// Host label: "Admiral" for the Admiral host, otherwise the Harbor's name when known, else its ID.
        /// </summary>
        /// <param name="harborId">Harbor ID, or null for the Admiral host.</param>
        /// <param name="harborNames">Harbor names by ID.</param>
        /// <returns>Label.</returns>
        public static string Host(string? harborId, IReadOnlyDictionary<string, string>? harborNames)
        {
            if (String.IsNullOrEmpty(harborId)) return "Admiral";
            if (harborNames != null && harborNames.TryGetValue(harborId!, out string? name) && !String.IsNullOrEmpty(name)) return name;
            return harborId!;
        }

        /// <summary>
        /// Account cell: the email as the server returns it (masked per the identity display setting), or "-".
        /// </summary>
        /// <param name="login">Login.</param>
        /// <returns>Text.</returns>
        public static string Account(RuntimeLogin login)
        {
            if (login == null) return "-";
            if (!String.IsNullOrEmpty(login.AccountEmail)) return login.AccountEmail!;
            if (login.Mode == RuntimeLoginModeEnum.ApiKey) return login.HasApiKey ? "API key ..." + (login.ApiKeyPreview ?? "") : "API key not set";
            return "-";
        }

        /// <summary>
        /// The used percent of the five-hour window in the newest snapshot, or null.
        /// </summary>
        /// <param name="usage">Login usage, or null.</param>
        /// <returns>Percent or null.</returns>
        public static double? FiveHour(RuntimeLoginUsage? usage)
        {
            return Window(usage, FiveHourMinutes, new[] { "five_hour", "5h", "primary", "session" });
        }

        /// <summary>
        /// The used percent of the weekly window in the newest snapshot, or null.
        /// </summary>
        /// <param name="usage">Login usage, or null.</param>
        /// <returns>Percent or null.</returns>
        public static double? Weekly(RuntimeLoginUsage? usage)
        {
            return Window(usage, WeeklyMinutes, new[] { "seven_day", "weekly", "week", "secondary" });
        }

        /// <summary>
        /// A usage bar that reads without color: <c>##--- 38%</c> (one <c>#</c> per 20 percent used), or <c>-</c> when unknown.
        /// </summary>
        /// <param name="usedPercent">Used percent, or null when unknown.</param>
        /// <returns>Text.</returns>
        public static string Bar(double? usedPercent)
        {
            if (!usedPercent.HasValue) return "-";
            double clamped = Math.Max(0, Math.Min(100, usedPercent.Value));
            int filled = (int)Math.Round(clamped / 100.0 * BarCells, MidpointRounding.AwayFromZero);
            string percent = Math.Round(clamped).ToString("0", CultureInfo.InvariantCulture) + "%";
            return new string('#', filled) + new string('-', BarCells - filled) + " " + percent.PadLeft(4);
        }

        /// <summary>
        /// Captains bound to the login, from its usage read (at most 100), or null when not loaded.
        /// </summary>
        /// <param name="usage">Usage, or null.</param>
        /// <returns>Count or null.</returns>
        public static int? CaptainCount(RuntimeLoginUsage? usage)
        {
            return usage?.CaptainIds?.Count;
        }

        /// <summary>
        /// Label of a usage window: "5-hour" and "Weekly" for the plan windows, otherwise the window's own name.
        /// </summary>
        /// <param name="window">Window.</param>
        /// <returns>Label.</returns>
        /// <exception cref="ArgumentNullException">Thrown when window is null.</exception>
        public static string WindowLabel(UsageWindow window)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));
            string name = window.Name ?? "";
            if (window.WindowMinutes == FiveHourMinutes || name.IndexOf("five_hour", StringComparison.OrdinalIgnoreCase) >= 0) return "5-hour";
            if (window.WindowMinutes == WeeklyMinutes || name.IndexOf("seven_day", StringComparison.OrdinalIgnoreCase) >= 0) return "Weekly";
            return name.Length > 0 ? name : "-";
        }

        /// <summary>
        /// English words for a login mode, matching the dashboard and Helm.
        /// </summary>
        /// <param name="mode">Mode.</param>
        /// <returns>Words.</returns>
        public static string ModeWords(RuntimeLoginModeEnum mode)
        {
            switch (mode)
            {
                case RuntimeLoginModeEnum.HostDefault: return "Host default login";
                case RuntimeLoginModeEnum.ApiKey: return "API key";
                default: return "Own directory";
            }
        }

        /// <summary>
        /// English name of a host platform, or an empty string when unknown.
        /// </summary>
        /// <param name="platform">Platform.</param>
        /// <returns>Name.</returns>
        public static string PlatformWords(HostPlatformEnum platform)
        {
            switch (platform)
            {
                case HostPlatformEnum.MacOs: return "macOS";
                case HostPlatformEnum.Windows: return "Windows";
                case HostPlatformEnum.Linux: return "Linux";
                default: return "";
            }
        }

        /// <summary>
        /// English words for the outcome of the last idle renewal.
        /// </summary>
        /// <param name="outcome">Outcome.</param>
        /// <returns>Words.</returns>
        public static string RenewalWords(RuntimeLoginRenewalOutcomeEnum outcome)
        {
            switch (outcome)
            {
                case RuntimeLoginRenewalOutcomeEnum.NotNeeded: return "Not needed";
                case RuntimeLoginRenewalOutcomeEnum.Renewed: return "Renewed";
                case RuntimeLoginRenewalOutcomeEnum.InUse: return "Skipped, in use";
                case RuntimeLoginRenewalOutcomeEnum.Rejected: return "Rejected, sign in again";
                default: return "Failed";
            }
        }

        /// <summary>
        /// Shell label for a sign-in command.
        /// </summary>
        /// <param name="shell">Shell.</param>
        /// <returns>Label.</returns>
        public static string Shell(HostShellEnum shell)
        {
            switch (shell)
            {
                case HostShellEnum.PowerShell: return "PowerShell";
                case HostShellEnum.Cmd: return "Command Prompt";
                default: return "Shell (bash, zsh)";
            }
        }

        #endregion

        #region Private-Methods

        private static double? Window(RuntimeLoginUsage? usage, int minutes, string[] names)
        {
            if (usage == null || usage.Snapshots == null || usage.Snapshots.Count == 0) return null;
            UsageSnapshotView newest = usage.Snapshots.OrderByDescending(s => s.ObservedUtc ?? s.CapturedUtc).First();
            List<UsageWindow> matches = newest.Windows.Where(w => w.Model == null && w.UsedPercent.HasValue
                && (w.WindowMinutes == minutes || names.Any(n => (w.Name ?? "").IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0))).ToList();
            if (matches.Count == 0) return null;
            return matches.Max(w => w.UsedPercent);
        }

        #endregion
    }
}
