namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Models;

    /// <summary>
    /// Why an unfinished mission stands still, what comes next and the command for it, as the server told it.
    /// </summary>
    public static class MissionStandingText
    {
        /// <summary>
        /// Add the reason, the next step and the command, each one only when there is one and the screen does not show the
        /// same text already in the blocker section or as the failure reason. Adds nothing when the mission has no standing.
        /// </summary>
        /// <param name="doc">Document.</param>
        /// <param name="mission">Mission.</param>
        /// <param name="shownBlocker">The assignment blocker the screen shows, or null when it shows none.</param>
        /// <exception cref="ArgumentNullException">Thrown when doc or mission is null.</exception>
        public static void Render(OpsDocument doc, Mission mission, MissionAssignmentBlocker? shownBlocker)
        {
            ArgumentNullException.ThrowIfNull(doc);
            ArgumentNullException.ThrowIfNull(mission);
            MissionStanding? standing = mission.Standing;
            if (standing == null) return;

            string? reason = standing.Reason;
            if (!String.IsNullOrWhiteSpace(reason) && !Same(reason, shownBlocker?.Summary) && !Same(reason, mission.FailureReason))
                doc.Field("Reason", Say(doc.Loc, standing.ReasonKey, standing.ReasonParams, reason));

            string? next = standing.NextStep;
            if (!String.IsNullOrWhiteSpace(next) && !(shownBlocker?.Advice.Any(advice => Same(next, advice.Text)) ?? false))
                doc.Field("Next step", Say(doc.Loc, standing.NextStepKey, standing.NextStepParams, next));

            if (!String.IsNullOrWhiteSpace(standing.Command)) doc.Field("Command", standing.Command, doc.Theme.Accent);
        }

        /// <summary>
        /// A sentence of the standing in the active locale. A key the catalog does not know (a newer server) gives the
        /// English text, never the key.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="key">Catalog key, or null.</param>
        /// <param name="values">Values of the key's placeholders, or null.</param>
        /// <param name="english">English text.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when loc is null.</exception>
        public static string Say(ITextLocalizer loc, string? key, IReadOnlyDictionary<string, string>? values, string english)
        {
            ArgumentNullException.ThrowIfNull(loc);
            if (String.IsNullOrEmpty(key) || loc.T(key) == key) return english;
            return ServerWords.Say(loc, key, values, english);
        }

        private static bool Same(string text, string? shown)
        {
            return shown != null && String.Equals(text.Trim(), shown.Trim(), StringComparison.Ordinal);
        }
    }
}
