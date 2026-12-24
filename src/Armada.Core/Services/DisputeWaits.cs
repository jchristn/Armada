namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Tells the reviews that wait for the decision of a dispute (AwaitingAnswer, with a wait that names the disputed finding)
    /// from missions that wait for the answer to an escalation.
    /// </summary>
    internal static class DisputeWaits
    {
        /// <summary>
        /// Whether a wait is one for the decision of a dispute.
        /// </summary>
        /// <param name="wait">The wait, or null.</param>
        /// <returns>True when it names a finding.</returns>
        internal static bool IsDispute(MissionWait? wait)
        {
            return wait != null && wait.Status == MissionStatusEnum.AwaitingAnswer
                && !String.IsNullOrEmpty(wait.ReferenceId) && wait.ReferenceId.StartsWith(Constants.FindingIdPrefix, StringComparison.Ordinal);
        }

        /// <summary>
        /// The missions among these that wait for the decision of a dispute.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="missions">Missions, usually of one voyage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Their ids.</returns>
        internal static async Task<HashSet<string>> ReadAsync(DatabaseDriver database, IEnumerable<Mission> missions, CancellationToken token)
        {
            HashSet<string> waiting = new HashSet<string>(StringComparer.Ordinal);
            foreach (Mission mission in missions.Where(m => m.Status == MissionStatusEnum.AwaitingAnswer))
                if (IsDispute(await database.MissionWaits.ReadAsync(mission.Id, token).ConfigureAwait(false))) waiting.Add(mission.Id);
            return waiting;
        }
    }
}
