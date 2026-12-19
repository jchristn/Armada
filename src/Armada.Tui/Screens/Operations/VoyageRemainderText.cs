namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// What cancelling a voyage did not stop, in words: the missions that go on, by name, and those that could not be cancelled.
    /// </summary>
    public static class VoyageRemainderText
    {
        /// <summary>
        /// The text, as the dashboard words it after a cancel.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="result">What the Admiral answered, or null.</param>
        /// <returns>Text, or null when everything stopped.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the localizer is null.</exception>
        public static string? Of(LocalizationService loc, VoyageCancelResult? result)
        {
            ArgumentNullException.ThrowIfNull(loc);
            if (result == null || (result.ContinuingMissions <= 0 && result.NotCancelledMissions <= 0)) return null;
            List<string> lines = new List<string>();
            if (result.ContinuingMissions > 0)
            {
                lines.Add(loc.T("{count, plural, one {One mission goes on, because it already runs, is in review or lands. Open it to cancel it too.} other {# missions go on, because they already run, are in review or land. Open one to cancel it too.}}", LocalizationArgs.Of("count", result.ContinuingMissions)));
                lines.AddRange(result.Continuing.Select(m => "- " + (String.IsNullOrEmpty(m.Title) ? m.Id : m.Title)));
                int more = result.ContinuingMissions - result.Continuing.Count;
                if (more > 0) lines.Add(loc.T("{count, plural, one {And one more.} other {And # more.}}", LocalizationArgs.Of("count", more)));
            }

            if (result.NotCancelledMissions > 0) lines.Add(loc.T("{count, plural, one {One waiting mission could not be cancelled. Try again.} other {# waiting missions could not be cancelled. Try again.}}", LocalizationArgs.Of("count", result.NotCancelledMissions)) + (String.IsNullOrEmpty(result.FirstNotCancelledReason) ? "" : " " + result.FirstNotCancelledReason));
            return String.Join("\n", lines);
        }
    }
}
