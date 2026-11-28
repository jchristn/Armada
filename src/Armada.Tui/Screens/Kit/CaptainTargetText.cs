namespace Armada.Tui.Screens.Kit
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Services;

    /// <summary>
    /// Readable text for captain targets, selection strategies, their sources and the 1.6.0 login blocker reasons, shared
    /// by the target selector, the persona and pipeline editors and the mission's Captain Selection tab. Thread-safe.
    /// </summary>
    public static class CaptainTargetText
    {
        #region Public-Members

        /// <summary>
        /// Reason code a Harbor without runtime login support reports (named by the plan; not yet emitted by Core).
        /// </summary>
        public const string HarborLacksRuntimeLogins = "HarborLacksRuntimeLogins";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Translated text for a reason code: the login reasons that the shared catalog does not cover yet, otherwise
        /// the shared catalog key.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="code">Reason code, or null.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Reason(ITextLocalizer loc, string? code)
        {
            if (loc == null) throw new ArgumentNullException(nameof(loc));
            string? login = LoginReason(code);
            return login != null ? loc.T(login) : loc.T(UsageSelectionText.ReasonKey(code));
        }

        /// <summary>
        /// English text for the login and target reason codes added in 1.6.0, with the action that clears each, or null
        /// for any other code.
        /// </summary>
        /// <param name="code">Reason code, or null.</param>
        /// <returns>English text, or null.</returns>
        public static string? LoginReason(string? code)
        {
            switch (code)
            {
                case UsageSelectionReasonCodes.LoginSignedOut: return "The captain's login is signed out, expired, unreachable or inactive. Sign it in again and verify it on the Logins tab.";
                case UsageSelectionReasonCodes.LoginConcurrencyLimit: return "The captain's login already runs its maximum missions. Wait, or raise the login's concurrency limit.";
                case UsageSelectionReasonCodes.LoginCooldown: return "The captain's login is cooling down after a provider limit. Wait for the cooldown, or target another login.";
                case UsageSelectionReasonCodes.LoginMismatch: return "The captain is not bound to the login the target names. Bind it to that login, or change the target.";
                case UsageSelectionReasonCodes.TargetMismatch: return "The captain does not match the target's captain, runtime or model.";
                case UsageSelectionReasonCodes.ApiKeyLogin: return "The login uses an API key and has no plan windows.";
                case UsageSelectionReasonCodes.LessRemainingAllowance: return "Another login has more remaining allowance.";
                case UsageSelectionReasonCodes.MoreRemainingAllowance: return "Another login is being drained first.";
                case UsageSelectionReasonCodes.UnknownUsageRankedLast: return "Usage for this login is unknown, so logins with known headroom rank first.";
                case HarborLacksRuntimeLogins: return "The captain's Harbor is too old to run logins. Update the Harbor, or unbind the captain from its login.";
                default: return null;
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
                case CaptainTargetSourceEnum.Persona: return "Persona";
                case CaptainTargetSourceEnum.Server: return "Server setting";
                default: return "Unknown";
            }
        }

        /// <summary>
        /// One-line description of a target ("Lowest usage ClaudeCode, strict").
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
                    parts.Add(loc.T(lowest ? "Lowest usage" : "Any") + " " + (target.Runtime?.ToString() ?? "-") + (target.Model != null ? " (" + target.Model + ")" : ""));
                    break;
            }

            if (target.Strategy != null && !lowest) parts.Add(loc.T(Strategy(target.Strategy)));
            if (target.Strict) parts.Add(loc.T("strict"));
            return String.Join(", ", parts);
        }

        /// <summary>
        /// A remaining-allowance percent as "62% left".
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="percent">Percent from 0 to 100.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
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
