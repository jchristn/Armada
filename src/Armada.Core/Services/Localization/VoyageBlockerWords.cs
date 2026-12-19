namespace Armada.Core.Services.Localization
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// Puts server messages on the explanation of a voyage or a mission: the key, its values and the English text together.
    /// </summary>
    public static class VoyageBlockerWords
    {
        /// <summary>
        /// Word a blocker.
        /// </summary>
        /// <param name="blocker">Blocker.</param>
        /// <param name="message">Message.</param>
        /// <returns>The same blocker.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static VoyageBlocker Say(this VoyageBlocker blocker, ServerMessage message)
        {
            ArgumentNullException.ThrowIfNull(blocker);
            ArgumentNullException.ThrowIfNull(message);
            blocker.Summary = message.Text;
            blocker.SummaryKey = message.Key;
            blocker.SummaryParams = message.CopyParams();
            return blocker;
        }

        /// <summary>
        /// Word why one mission waits.
        /// </summary>
        /// <param name="blocker">Blocker.</param>
        /// <param name="message">Message.</param>
        /// <returns>The same blocker.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static MissionAssignmentBlocker Say(this MissionAssignmentBlocker blocker, ServerMessage message)
        {
            ArgumentNullException.ThrowIfNull(blocker);
            ArgumentNullException.ThrowIfNull(message);
            blocker.Summary = message.Text;
            blocker.SummaryKey = message.Key;
            blocker.SummaryParams = message.CopyParams();
            return blocker;
        }

        /// <summary>
        /// Word a report.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <param name="message">Message.</param>
        /// <returns>The same report.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static VoyageBlockerReport Say(this VoyageBlockerReport report, ServerMessage message)
        {
            ArgumentNullException.ThrowIfNull(report);
            ArgumentNullException.ThrowIfNull(message);
            report.Summary = message.Text;
            report.SummaryKey = message.Key;
            report.SummaryParams = message.CopyParams();
            return report;
        }
    }
}
