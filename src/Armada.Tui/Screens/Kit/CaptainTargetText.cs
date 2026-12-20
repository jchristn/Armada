namespace Armada.Tui.Screens.Kit
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Services;

    /// <summary>
    /// Readable text for captain targets, selection strategies, their sources and the 1.6.0 login blocker reasons, shared
    /// by the target selector, the employee and pipeline editors and the mission's Captain Selection tab. Thread-safe.
    /// </summary>
    public static class CaptainTargetText
    {
        #region Public-Members

        /// <summary>
        /// Reason code a Harbor without runtime login support reports (the shared <see cref="UsageSelectionReasonCodes.HarborLacksRuntimeLogins"/>).
        /// </summary>
        public const string HarborLacksRuntimeLogins = UsageSelectionReasonCodes.HarborLacksRuntimeLogins;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Translated text for a reason code, from the shared catalog key (<see cref="UsageSelectionText.ReasonKey"/>).
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="code">Reason code, or null.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Reason(ITextLocalizer loc, string? code)
        {
            if (loc == null) throw new ArgumentNullException(nameof(loc));
            return loc.T(UsageSelectionText.ReasonKey(code));
        }

        /// <summary>
        /// English text for the login, target and ranking reason codes added in 1.6.0 (from the shared catalog), with the
        /// action that clears each, or null for any other code.
        /// </summary>
        /// <param name="code">Reason code, or null.</param>
        /// <returns>English text, or null.</returns>
        public static string? LoginReason(string? code)
        {
            switch (code)
            {
                case UsageSelectionReasonCodes.LoginSignedOut:
                case UsageSelectionReasonCodes.LoginInactive:
                case UsageSelectionReasonCodes.LoginConcurrencyLimit:
                case UsageSelectionReasonCodes.LoginCooldown:
                case UsageSelectionReasonCodes.LoginMismatch:
                case UsageSelectionReasonCodes.TargetMismatch:
                case UsageSelectionReasonCodes.ApiKeyLogin:
                case UsageSelectionReasonCodes.HarborLacksRuntimeLogins:
                case UsageSelectionReasonCodes.LessRemainingAllowance:
                case UsageSelectionReasonCodes.MoreRemainingAllowance:
                case UsageSelectionReasonCodes.UnknownUsageRankedLast:
                case UsageSelectionReasonCodes.ApiKeyRankedAfterSubscription:
                case UsageSelectionReasonCodes.MoreApiKeySpend:
                case UsageSelectionReasonCodes.LowerRoutingPreference:
                case UsageSelectionReasonCodes.TieBreak:
                case UsageSelectionReasonCodes.SlowerStageDuration:
                case UsageSelectionReasonCodes.UsageCaptureDisabled:
                    return UsageSelectionText.ForReason(code);
                default:
                    return null;
            }
        }

        /// <summary>
        /// English label of a strategy ("Server setting" for null).
        /// </summary>
        /// <param name="strategy">Strategy, or null.</param>
        /// <returns>English label.</returns>
        public static string Strategy(CaptainSelectionStrategyEnum? strategy)
        {
            switch (strategy)
            {
                case CaptainSelectionStrategyEnum.FirstAvailable: return "First available";
                case CaptainSelectionStrategyEnum.MostRemainingAllowance: return "Lowest usage";
                case CaptainSelectionStrategyEnum.MostUsedAllowance: return "Drain one login first";
                case CaptainSelectionStrategyEnum.Fastest: return "Fastest";
                default: return "Server setting";
            }
        }

        /// <summary>
        /// English label of where a target or strategy came from.
        /// </summary>
        /// <param name="source">Source, or null.</param>
        /// <returns>English label.</returns>
        public static string Source(CaptainTargetSourceEnum? source)
        {
            switch (source)
            {
                case CaptainTargetSourceEnum.Mission: return "Mission";
                case CaptainTargetSourceEnum.Voyage: return "Voyage assignment";
                case CaptainTargetSourceEnum.Stage: return "Pipeline stage";
                case CaptainTargetSourceEnum.Employee: return "Employee";
                case CaptainTargetSourceEnum.Server: return "Server setting";
                case CaptainTargetSourceEnum.Executive: return "Employee that asked for the work";
                default: return "Unknown";
            }
        }

        /// <summary>
        /// One-line description of a target ("Lowest usage Claude Code, strict").
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="target">Target, or null for default routing.</param>
        /// <param name="captainName">Resolves a captain id to a name, or null.</param>
        /// <param name="loginName">Resolves a login id to a label, or null.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Describe(ITextLocalizer loc, CaptainTarget? target, Func<string, string?>? captainName = null, Func<string, string?>? loginName = null)
        {
            if (loc == null) throw new ArgumentNullException(nameof(loc));
            if (target == null) return loc.T("Default routing");
            List<string> parts = new List<string>();
            bool lowest = target.Kind == CaptainTargetKindEnum.Runtime && target.Strategy == CaptainSelectionStrategyEnum.MostRemainingAllowance;
            switch (target.Kind)
            {
                case CaptainTargetKindEnum.Captain:
                    parts.Add(loc.T("Captain") + " " + Name(target.CaptainId, captainName));
                    break;
                case CaptainTargetKindEnum.Login:
                    parts.Add(loc.T("Any captain on login") + " " + Name(target.LoginId, loginName));
                    break;
                default:
                    parts.Add(loc.T(lowest ? "Lowest usage" : "Any") + " " + (target.Runtime.HasValue ? loc.T(Armada.Tui.Screens.Build.CaptainForm.RuntimeLabel(target.Runtime.Value)) : "-") + (!String.IsNullOrEmpty(target.Model) ? " (" + target.Model + ")" : ""));
                    break;
            }

            if (target.Strategy != null && !lowest) parts.Add(loc.T(Strategy(target.Strategy)));
            if (target.Strict) parts.Add(loc.T("strict"));
            return String.Join(", ", parts);
        }

        /// <summary>
        /// How many captains match the target and how many could take the work now ("2 of 5 matching captains can run
        /// it now"), from a preview's <c>CandidateCount</c> and <c>EligibleCount</c>; empty when nothing was evaluated.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="candidateCount">Candidates the evaluation considered.</param>
        /// <param name="eligibleCount">Candidates that could be picked now.</param>
        /// <returns>Translated text, or an empty string.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Counts(ITextLocalizer loc, int candidateCount, int eligibleCount)
        {
            if (loc == null) throw new ArgumentNullException(nameof(loc));
            if (candidateCount <= 0) return "";
            return loc.T("{{eligible}} of {{count}} matching captains can run it now", LocalizationArgs.Of("eligible", eligibleCount.ToString(CultureInfo.InvariantCulture), "count", candidateCount.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>
        /// "62% left" for an available percent.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="percent">Available percent.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when loc is null.</exception>
        public static string Left(ITextLocalizer loc, double percent)
        {
            if (loc == null) throw new ArgumentNullException(nameof(loc));
            return loc.T("{{percent}}% left", LocalizationArgs.Of("percent", Math.Round(percent).ToString(CultureInfo.InvariantCulture)));
        }

        #endregion

        #region Private-Methods

        private static string Name(string? id, Func<string, string?>? resolve)
        {
            if (String.IsNullOrEmpty(id)) return "-";
            return resolve?.Invoke(id) ?? id;
        }

        #endregion
    }
}
