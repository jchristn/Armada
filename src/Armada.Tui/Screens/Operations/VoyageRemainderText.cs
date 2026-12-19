namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// What cancelling one or more voyages did not stop, in words: the missions that go on, by name, and those that could not be cancelled.
    /// </summary>
    public static class VoyageRemainderText
    {
        /// <summary>
        /// The text, as the dashboard words it after a cancel.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="results">What the Admiral answered to each cancel.</param>
        /// <returns>Text, or null when everything stopped.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the localizer or the results are null.</exception>
        public static string? Of(LocalizationService loc, params VoyageCancelResult?[] results)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(results);
            List<VoyageCancelResult> answers = results.OfType<VoyageCancelResult>().ToList();
            int going = answers.Sum(r => r.ContinuingMissions);
            int left = answers.Sum(r => r.NotCancelledMissions);
            if (going <= 0 && left <= 0) return null;
            List<string> lines = new List<string>();
            if (going > 0)
            {
                lines.Add(loc.T("{count, plural, one {One mission goes on, because it already runs, is in review or lands. Open it to cancel it too.} other {# missions go on, because they already run, are in review or land. Open one to cancel it too.}}", LocalizationArgs.Of("count", going)));
                List<ContinuingMission> named = answers.SelectMany(r => r.Continuing).ToList();
                lines.AddRange(named.Select(m => "- " + (String.IsNullOrEmpty(m.Title) ? m.Id : m.Title)));
                int more = going - named.Count;
                if (more > 0) lines.Add(loc.T("{count, plural, one {And one more.} other {And # more.}}", LocalizationArgs.Of("count", more)));
            }

            string? reason = answers.Select(r => r.FirstNotCancelledReason).FirstOrDefault(r => !String.IsNullOrEmpty(r));
            if (left > 0) lines.Add(loc.T("{count, plural, one {One waiting mission could not be cancelled. Try again.} other {# waiting missions could not be cancelled. Try again.}}", LocalizationArgs.Of("count", left)) + (reason == null ? "" : " " + reason));
            return String.Join("\n", lines);
        }
    }
}
