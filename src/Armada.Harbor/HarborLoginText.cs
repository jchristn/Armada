namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Logins;

    /// <summary>
    /// Operator wording for the Logins tab: status names, what is left of a login's limits, Admiral errors, and the name
    /// an adopted login gets.
    /// </summary>
    public static class HarborLoginText
    {
        #region Public-Methods

        /// <summary>
        /// A status in plain words.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>Text.</returns>
        public static string Status(RuntimeLoginStatusEnum status)
        {
            switch (status)
            {
                case RuntimeLoginStatusEnum.SignedIn: return HarborText.T("Signed in");
                case RuntimeLoginStatusEnum.SignedOut: return HarborText.T("Signed out");
                case RuntimeLoginStatusEnum.Expired: return HarborText.T("Expired");
                case RuntimeLoginStatusEnum.Unreachable: return HarborText.T("Host unreachable");
                case RuntimeLoginStatusEnum.Error: return HarborText.T("Check failed");
                case RuntimeLoginStatusEnum.Unverified:
                default:
                    return HarborText.T("Not verified");
            }
        }

        /// <summary>
        /// The resource brush for a status: success, warning, danger or idle (each readable in light and dark).
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>Resource key.</returns>
        public static string StatusBrush(RuntimeLoginStatusEnum status)
        {
            switch (status)
            {
                case RuntimeLoginStatusEnum.SignedIn: return "HarborSuccessBrush";
                case RuntimeLoginStatusEnum.SignedOut:
                case RuntimeLoginStatusEnum.Expired:
                    return "HarborWarningBrush";
                case RuntimeLoginStatusEnum.Unreachable:
                case RuntimeLoginStatusEnum.Error:
                    return "HarborDangerBrush";
                case RuntimeLoginStatusEnum.Unverified:
                default:
                    return "HarborIdleBrush";
            }
        }

        /// <summary>
        /// A login mode in plain words.
        /// </summary>
        /// <param name="mode">Mode.</param>
        /// <returns>Text.</returns>
        public static string Mode(RuntimeLoginModeEnum mode)
        {
            switch (mode)
            {
                case RuntimeLoginModeEnum.HostDefault: return HarborText.T("Host default");
                case RuntimeLoginModeEnum.ApiKey: return HarborText.T("API key");
                case RuntimeLoginModeEnum.ConfigDirectory:
                default:
                    return HarborText.T("Own directory");
            }
        }

        /// <summary>
        /// What is left of a tracked login's limits, in the plan's words ("19% of the 5-hour limit left, 36% of the weekly
        /// limit left"), or a short reason when nothing is known; null for a login the Admiral does not track (it has no
        /// usage to show).
        /// </summary>
        /// <param name="entry">The login.</param>
        /// <param name="usage">The Admiral's usage for it, or null.</param>
        /// <returns>The sentence, or null.</returns>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public static string? Usage(RuntimeLoginLocalEntry entry, RuntimeLoginUsageSummary? usage)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (!entry.IsTracked) return null;
            if (usage == null || (!usage.FiveHourUsedPercent.HasValue && !usage.WeeklyUsedPercent.HasValue))
                return HarborText.T(entry.Mode == RuntimeLoginModeEnum.ApiKey ? "API key: no plan limits" : "No usage reported yet");
            List<string> parts = new List<string>();
            if (usage.FiveHourUsedPercent.HasValue) parts.Add(HarborText.T("{{percent}} of the 5-hour limit left", "percent", Left(usage.FiveHourUsedPercent.Value)));
            if (usage.WeeklyUsedPercent.HasValue) parts.Add(HarborText.T("{{percent}} of the weekly limit left", "percent", Left(usage.WeeklyUsedPercent.Value)));
            string joined = String.Join(", ", parts);
            return usage.Stale ? HarborText.T("{{usage}} (stale)", "usage", joined) : joined;
        }

        /// <summary>
        /// The brush for the usage line: the warning color when either window has less than 20 percent left, otherwise
        /// the secondary text color.
        /// </summary>
        /// <param name="usage">Usage, or null.</param>
        /// <returns>Resource key.</returns>
        public static string UsageBrush(RuntimeLoginUsageSummary? usage)
        {
            if (usage == null) return "HarborSecondaryTextBrush";
            double used = Math.Max(usage.FiveHourUsedPercent ?? 0, usage.WeeklyUsedPercent ?? 0);
            return used > 80 ? "HarborWarningBrush" : "HarborSecondaryTextBrush";
        }

        /// <summary>
        /// Where a login keeps its sign-in: its directory, the harness's default location for a host default login, or,
        /// for an API-key login with no directory, that it runs with a key instead of a sign-in.
        /// </summary>
        /// <param name="entry">The login.</param>
        /// <returns>The directory or a sentence.</returns>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public static string Location(RuntimeLoginLocalEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (entry.Mode != RuntimeLoginModeEnum.HostDefault && !String.IsNullOrWhiteSpace(entry.ConfigDirectory)) return entry.ConfigDirectory!;
            if (entry.Mode == RuntimeLoginModeEnum.ApiKey) return HarborText.T("Runs with an API key Armada holds on this computer; no sign-in directory");
            return HarborText.T("The harness's default location for this computer's user");
        }

        /// <summary>
        /// What an Admiral error means for the operator.
        /// </summary>
        /// <param name="ex">Error.</param>
        /// <param name="admiralLocal">Whether the Admiral is on this computer.</param>
        /// <returns>One sentence.</returns>
        /// <exception cref="ArgumentNullException">ex is null.</exception>
        public static string ApiError(ArmadaApiException ex, bool admiralLocal)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            if (ex.StatusCode == 0) return HarborText.T("cannot reach the Admiral ({{detail}}).", "detail", HarborUi.ApiErrorDetail(ex));
            if (ex.StatusCode == 401 || ex.StatusCode == 403)
                return HarborText.T("not authorized; the account signed in here may not do this.");
            if (ex.StatusCode == 404) return HarborText.T("the Admiral does not know this Harbor or its logins ({{detail}}).", "detail", ex.Message);
            return ex.Message;
        }

        /// <summary>
        /// The name an adopted login gets: "Host default" for a harness's default location, else the directory's last
        /// segment, at most 64 characters.
        /// </summary>
        /// <param name="entry">The login.</param>
        /// <returns>The name.</returns>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public static string AdoptName(RuntimeLoginLocalEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            string name = entry.Mode == RuntimeLoginModeEnum.HostDefault ? "Host default" : entry.Label;
            return name.Length > 64 ? name.Substring(0, 64) : name;
        }

        #endregion

        #region Private-Methods

        private static string Left(double usedPercent)
        {
            return Math.Round(100 - Math.Max(0, Math.Min(100, usedPercent))).ToString("0", HarborText.Culture) + "%";
        }

        #endregion
    }
}
