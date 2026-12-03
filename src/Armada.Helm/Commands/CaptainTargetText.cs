namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Parses the <c>--strategy</c> values and renders captain targets as plain operator text.
    /// </summary>
    public static class CaptainTargetText
    {
        #region Public-Members

        /// <summary>
        /// The accepted <c>--strategy</c> spellings, for help and error text.
        /// </summary>
        public static string AcceptedStrategies
        {
            get { return "lowest-usage, first-available, drain, fastest"; }
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Parse a <c>--strategy</c> value: <c>lowest-usage</c>, <c>first-available</c>, <c>drain</c> or <c>fastest</c>, or
        /// the enum names <c>MostRemainingAllowance</c>, <c>FirstAvailable</c>, <c>MostUsedAllowance</c> and <c>Fastest</c>,
        /// in any case.
        /// </summary>
        /// <param name="value">Value to parse.</param>
        /// <param name="strategy">The parsed strategy.</param>
        /// <returns>True when the value is known.</returns>
        public static bool TryParseStrategy(string? value, out CaptainSelectionStrategyEnum strategy)
        {
            strategy = CaptainSelectionStrategyEnum.FirstAvailable;
            if (String.IsNullOrWhiteSpace(value)) return false;
            string key = value.Trim().Replace("-", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal).ToLowerInvariant();
            switch (key)
            {
                case "lowestusage":
                case "mostremainingallowance":
                    strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance;
                    return true;
                case "firstavailable":
                    strategy = CaptainSelectionStrategyEnum.FirstAvailable;
                    return true;
                case "drain":
                case "mostusedallowance":
                    strategy = CaptainSelectionStrategyEnum.MostUsedAllowance;
                    return true;
                case "fastest":
                    strategy = CaptainSelectionStrategyEnum.Fastest;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// The CLI spelling of a strategy.
        /// </summary>
        /// <param name="strategy">Strategy.</param>
        /// <returns>lowest-usage, first-available, drain or fastest.</returns>
        public static string StrategyName(CaptainSelectionStrategyEnum strategy)
        {
            switch (strategy)
            {
                case CaptainSelectionStrategyEnum.MostRemainingAllowance: return "lowest-usage";
                case CaptainSelectionStrategyEnum.MostUsedAllowance: return "drain";
                case CaptainSelectionStrategyEnum.Fastest: return "fastest";
                default: return "first-available";
            }
        }

        /// <summary>
        /// The operator words for a strategy, the same on every surface: "Lowest usage", "Drain one login first",
        /// "First available".
        /// </summary>
        /// <param name="strategy">Strategy.</param>
        /// <returns>Words.</returns>
        public static string StrategyLabel(CaptainSelectionStrategyEnum strategy)
        {
            switch (strategy)
            {
                case CaptainSelectionStrategyEnum.MostRemainingAllowance: return "Lowest usage";
                case CaptainSelectionStrategyEnum.MostUsedAllowance: return "Drain one login first";
                case CaptainSelectionStrategyEnum.Fastest: return "Fastest";
                default: return "First available";
            }
        }

        /// <summary>
        /// One line describing a target, for example "Any Codex captain (lowest-usage, strict)".
        /// </summary>
        /// <param name="target">Target, or null for default routing.</param>
        /// <param name="displayName">Name of the captain or login the target names, when known.</param>
        /// <returns>Description.</returns>
        public static string Describe(CaptainTarget? target, string? displayName = null)
        {
            if (target == null) return "Default routing";
            string subject;
            switch (target.Kind)
            {
                case CaptainTargetKindEnum.Captain:
                    subject = "Captain " + (displayName ?? target.CaptainId ?? "?");
                    break;
                case CaptainTargetKindEnum.Login:
                    subject = "Any captain on login " + (displayName ?? target.LoginId ?? "?");
                    break;
                default:
                    subject = "Any " + (target.Runtime.HasValue ? Armada.Helm.Rendering.RuntimeLoginRendering.RuntimeText(target.Runtime.Value) : "?") + " captain"
                        + (String.IsNullOrEmpty(target.Model) ? "" : " using " + target.Model);
                    break;
            }

            List<string> notes = new List<string>();
            if (target.Strategy.HasValue) notes.Add(StrategyName(target.Strategy.Value));
            notes.Add(target.Strict ? "strict" : "may fall back");
            return subject + " (" + String.Join(", ", notes) + ")";
        }

        #endregion
    }
}
