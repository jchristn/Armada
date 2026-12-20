namespace Armada.Tui.Screens.Build
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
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
        /// Whether a signed-in login's sign-in ends within <paramref name="days"/> (the dashboard's "Sign-in expires soon").
        /// Renewal refreshes the access token, not the sign-in, so only signing in again moves this date.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="nowUtc">Current time.</param>
        /// <param name="days">Warning window in days (RuntimeLogins.ExpiryWarningDays, 7 by default).</param>
        /// <returns>True when the sign-in ends soon.</returns>
        /// <exception cref="ArgumentNullException">login is null.</exception>
        public static bool ExpiresSoon(RuntimeLogin login, DateTime nowUtc, int days = 7)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            return login.Status == RuntimeLoginStatusEnum.SignedIn && login.LoginExpiresUtc.HasValue && login.LoginExpiresUtc.Value - nowUtc <= TimeSpan.FromDays(days);
        }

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
        /// Status cell: the text marker and the status words; an inactive (drained) login reads "Inactive" (the dashboard's word) because no new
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
            if (!login.Active) return StatusBadge.Marker(StatusSeverity(login)) + " " + translate("Inactive");
            return StatusBadge.Marker(Severity(login.Status)) + " " + translate(StatusWords(login.Status));
        }

        /// <summary>
        /// Status with both facts for an inactive login: "Signed out, inactive" (the dashboard shows the sign-in status
        /// and an Inactive tag). An active login reads as <see cref="Status(RuntimeLogin, Func{string, string})"/>.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="translate">Translator for the English words.</param>
        /// <param name="inactive">Turns the translated status words into the translated "{{status}}, inactive" text.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string StatusLong(RuntimeLogin login, Func<string, string> translate, Func<string, string> inactive)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            if (translate == null) throw new ArgumentNullException(nameof(translate));
            if (inactive == null) throw new ArgumentNullException(nameof(inactive));
            if (login.Active) return Status(login, translate);
            return StatusBadge.Marker(StatusSeverity(login)) + " " + inactive(translate(StatusWords(login.Status)));
        }

        /// <summary>
        /// Status cell for a column width: <see cref="StatusLong"/> when it fits, otherwise
        /// <see cref="Status(RuntimeLogin, Func{string, string})"/>.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="translate">Translator for the English words.</param>
        /// <param name="inactive">Turns the translated status words into the translated "{{status}}, inactive" text.</param>
        /// <param name="width">Cell width in cells.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string StatusFit(RuntimeLogin login, Func<string, string> translate, Func<string, string> inactive, int width)
        {
            string full = StatusLong(login, translate, inactive);
            return TextCells.Width(full) <= width ? full : Status(login, translate);
        }

        /// <summary>
        /// English words for a login with no plan limits to show, as the dashboard says them: "API key: no plan limits"
        /// for an API-key login, otherwise "No usage yet".
        /// </summary>
        /// <param name="login">Login.</param>
        /// <returns>Words.</returns>
        /// <exception cref="ArgumentNullException">Thrown when login is null.</exception>
        public static string NoLimitsWords(RuntimeLogin login)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            return login.Mode == RuntimeLoginModeEnum.ApiKey ? "API key: no plan limits" : "No usage yet";
        }

        /// <summary>
        /// Severity of the status cell: the sign-in status's, raised to a warning for an inactive login (no new mission
        /// starts on it).
        /// </summary>
        /// <param name="login">Login.</param>
        /// <returns>Severity.</returns>
        /// <exception cref="ArgumentNullException">Thrown when login is null.</exception>
        public static StatusSeverityEnum StatusSeverity(RuntimeLogin login)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            StatusSeverityEnum severity = Severity(login.Status);
            if (login.Active || severity == StatusSeverityEnum.Error) return severity;
            return StatusSeverityEnum.Warning;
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
        /// Host label of a login: the server's <see cref="RuntimeLogin.HostName"/> when present (the Harbor's name or
        /// "Admiral"), otherwise <see cref="Host(string, IReadOnlyDictionary{string, string})"/>.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="harborNames">Harbor names by ID, used when the server sent no host name.</param>
        /// <returns>Label.</returns>
        /// <exception cref="ArgumentNullException">Thrown when login is null.</exception>
        public static string HostOf(RuntimeLogin login, IReadOnlyDictionary<string, string>? harborNames)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            if (!String.IsNullOrWhiteSpace(login.HostName)) return login.HostName!;
            return Host(login.HarborId, harborNames);
        }

        /// <summary>
        /// Account cell: the email as the server returns it (masked per the identity display setting), or "-".
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="loc">Text localizer, or null for English.</param>
        /// <returns>Text.</returns>
        public static string Account(RuntimeLogin login, ITextLocalizer? loc = null)
        {
            if (login == null) return "-";
            if (!String.IsNullOrEmpty(login.AccountEmail)) return login.AccountEmail!;
            ITextLocalizer words = loc ?? new LocalizationService();
            if (login.Mode == RuntimeLoginModeEnum.ApiKey) return login.HasApiKey ? words.T("API key ...{{preview}}", LocalizationArgs.Of("preview", login.ApiKeyPreview ?? "")) : words.T("API key not set");
            return "-";
        }

        /// <summary>
        /// The identity a login runs as, as the dashboard shows it: the account email when the harness reported one,
        /// otherwise the login name.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <returns>Text, or "-" for a null login.</returns>
        public static string Identity(RuntimeLogin login)
        {
            if (login == null) return "-";
            if (!String.IsNullOrWhiteSpace(login.AccountEmail)) return login.AccountEmail!.Trim();
            return String.IsNullOrEmpty(login.Name) ? "-" : login.Name;
        }

        /// <summary>
        /// The login name when it adds something to <see cref="Identity"/> (an account is shown and the name differs
        /// from it), otherwise an empty string.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <returns>Text.</returns>
        public static string SecondaryName(RuntimeLogin login)
        {
            if (login == null || String.IsNullOrWhiteSpace(login.AccountEmail)) return "";
            return String.Equals(login.AccountEmail!.Trim(), (login.Name ?? "").Trim(), StringComparison.OrdinalIgnoreCase) ? "" : login.Name ?? "";
        }

        /// <summary>
        /// The percent left of a window from its used percent (clamped to 0..100), or null when unknown.
        /// </summary>
        /// <param name="usedPercent">Used percent, or null.</param>
        /// <returns>Percent left, or null.</returns>
        public static double? LeftOf(double? usedPercent)
        {
            if (!usedPercent.HasValue) return null;
            return 100 - Math.Max(0, Math.Min(100, usedPercent.Value));
        }

        /// <summary>
        /// The percent left as text (<c>19%</c>), or <c>-</c> when unknown.
        /// </summary>
        /// <param name="usedPercent">Used percent, or null.</param>
        /// <returns>Text.</returns>
        public static string LeftPercent(double? usedPercent)
        {
            double? left = LeftOf(usedPercent);
            if (!left.HasValue) return "-";
            return Math.Round(left.Value).ToString("0", CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>
        /// A usage bar with the percent left, as the dashboard shows it: the bar fills with what is used (one <c>#</c>
        /// per 20 percent) and the number is what is left, <c>####-  19%</c>; <c>-</c> when unknown. Reads without color.
        /// </summary>
        /// <param name="usedPercent">Used percent, or null when unknown.</param>
        /// <returns>Text.</returns>
        public static string LeftBar(double? usedPercent)
        {
            if (!usedPercent.HasValue) return "-";
            double clamped = Math.Max(0, Math.Min(100, usedPercent.Value));
            int filled = (int)Math.Round(clamped / 100.0 * BarCells, MidpointRounding.AwayFromZero);
            return new string('#', filled) + new string('-', BarCells - filled) + " " + LeftPercent(usedPercent).PadLeft(4);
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
