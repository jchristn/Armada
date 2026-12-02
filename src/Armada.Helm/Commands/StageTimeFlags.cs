namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Parses the stage time flags (1.7.0) of <see cref="StageTimeFlagSettings"/> and renders stage time values.
    /// </summary>
    public class StageTimeFlags
    {
        #region Public-Members

        /// <summary>The word that clears a setting so it inherits.</summary>
        public const string InheritWord = "inherit";

        /// <summary>Whether --first-response-timeout was given.</summary>
        public bool HasFirstResponseTimeout { get; private set; } = false;

        /// <summary>First-response timeout in milliseconds, or null to inherit.</summary>
        public int? FirstResponseTimeoutMs { get; private set; } = null;

        /// <summary>Whether --stage-budget was given.</summary>
        public bool HasStageBudget { get; private set; } = false;

        /// <summary>Stage budget in minutes, or null to inherit.</summary>
        public int? StageBudgetMinutes { get; private set; } = null;

        /// <summary>Whether --overrun-action was given.</summary>
        public bool HasOverrunAction { get; private set; } = false;

        /// <summary>Overrun action, or null to inherit.</summary>
        public StageOverrunActionEnum? OverrunAction { get; private set; } = null;

        /// <summary>Usage error, or null when the flags parsed.</summary>
        public string? Error { get; private set; } = null;

        /// <summary>Whether any flag was given.</summary>
        public bool Any
        {
            get { return HasFirstResponseTimeout || HasStageBudget || HasOverrunAction; }
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Parse the flags.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <returns>The parsed flags; <see cref="Error"/> is set on a bad value.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public static StageTimeFlags Parse(StageTimeFlagSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            StageTimeFlags flags = new StageTimeFlags();
            if (settings.FirstResponseTimeout != null)
            {
                flags.HasFirstResponseTimeout = true;
                int? seconds;
                if (!TryWhole(settings.FirstResponseTimeout, StageTimeLimits.MinFirstResponseTimeoutMs / 1000, StageTimeLimits.MaxFirstResponseTimeoutMs / 1000, out seconds))
                {
                    flags.Error = "--first-response-timeout must be 1 to 1800 seconds, or inherit.";
                    return flags;
                }

                flags.FirstResponseTimeoutMs = seconds.HasValue ? seconds.Value * 1000 : null;
            }

            if (settings.StageBudget != null)
            {
                flags.HasStageBudget = true;
                int? minutes;
                if (!TryWhole(settings.StageBudget, StageTimeLimits.MinStageBudgetMinutes, StageTimeLimits.MaxStageBudgetMinutes, out minutes))
                {
                    flags.Error = "--stage-budget must be 1 to 1440 minutes, or inherit.";
                    return flags;
                }

                flags.StageBudgetMinutes = minutes;
            }

            if (settings.OverrunAction != null)
            {
                flags.HasOverrunAction = true;
                StageOverrunActionEnum? action;
                if (!TryAction(settings.OverrunAction, out action))
                {
                    flags.Error = "--overrun-action must be reroute, warn, fail or inherit.";
                    return flags;
                }

                flags.OverrunAction = action;
            }

            return flags;
        }

        /// <summary>
        /// Put the given flags on a request body (an inherit flag sends null, which clears the value).
        /// </summary>
        /// <param name="body">Request body.</param>
        /// <exception cref="ArgumentNullException">Thrown when body is null.</exception>
        public void ApplyTo(Dictionary<string, object?> body)
        {
            if (body == null) throw new ArgumentNullException(nameof(body));
            if (HasFirstResponseTimeout) body["FirstResponseTimeoutMs"] = FirstResponseTimeoutMs;
            if (HasStageBudget) body["StageBudgetMinutes"] = StageBudgetMinutes;
            if (HasOverrunAction) body["OverrunAction"] = OverrunAction?.ToString();
        }

        /// <summary>
        /// Plain text of stage time values, or "inherit" when none is set.
        /// </summary>
        /// <param name="firstResponseTimeoutMs">First-response timeout in milliseconds, or null.</param>
        /// <param name="stageBudgetMinutes">Stage budget in minutes, or null.</param>
        /// <param name="overrunAction">Overrun action, or null.</param>
        /// <returns>The text.</returns>
        public static string Describe(int? firstResponseTimeoutMs, int? stageBudgetMinutes, StageOverrunActionEnum? overrunAction)
        {
            List<string> parts = new List<string>();
            if (firstResponseTimeoutMs.HasValue) parts.Add("first response " + (firstResponseTimeoutMs.Value / 1000).ToString(CultureInfo.InvariantCulture) + " s");
            if (stageBudgetMinutes.HasValue) parts.Add("budget " + stageBudgetMinutes.Value.ToString(CultureInfo.InvariantCulture) + " min");
            if (overrunAction.HasValue) parts.Add("on overrun " + overrunAction.Value.ToString());
            return parts.Count == 0 ? InheritWord : String.Join(", ", parts);
        }

        #endregion

        #region Private-Methods

        private static bool TryWhole(string text, int min, int max, out int? value)
        {
            value = null;
            string trimmed = text.Trim();
            if (trimmed.Equals(InheritWord, StringComparison.OrdinalIgnoreCase)) return true;
            if (!Int32.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) || n < min || n > max) return false;
            value = n;
            return true;
        }

        private static bool TryAction(string text, out StageOverrunActionEnum? action)
        {
            action = null;
            string trimmed = text.Trim().ToLowerInvariant();
            switch (trimmed)
            {
                case InheritWord: return true;
                case "reroute":
                case "reroutethenescalate":
                    action = StageOverrunActionEnum.RerouteThenEscalate;
                    return true;
                case "warn":
                case "warnonly":
                    action = StageOverrunActionEnum.WarnOnly;
                    return true;
                case "fail":
                    action = StageOverrunActionEnum.Fail;
                    return true;
                default:
                    return false;
            }
        }

        #endregion
    }
}
