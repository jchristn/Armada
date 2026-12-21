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
    using Armada.Core.Settings;

    /// <summary>
    /// Whether a finished mission's work still waits for a merge. A voyage with landing mode None lands nothing, and when it
    /// settles its earlier stages become Complete all the same, so Complete alone does not say that the work landed.
    /// </summary>
    internal static class UnlandedBranch
    {
        /// <summary>
        /// Whether the mission finished, changed something, and its voyage left the landing to a merge that has not happened.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="vessel">Vessel of the mission, or null.</param>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when its work is only on its branch.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database, settings or mission is null.</exception>
        internal static async Task<bool> HoldsAsync(DatabaseDriver database, ArmadaSettings settings, Vessel? vessel, Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(mission);
            if (mission.Status != MissionStatusEnum.WorkProduced && mission.Status != MissionStatusEnum.Complete) return false;
            if (String.IsNullOrWhiteSpace(mission.BranchName) || MissionModeContract.IsReadOnly(mission.Mode)) return false;
            Voyage? voyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
            if (EffectiveLanding.Configured(voyage, vessel, settings) != LandingModeEnum.None && !await ParkedWork.IsParkedAsync(database, mission, token).ConfigureAwait(false)) return false;
            if (mission.Status == MissionStatusEnum.WorkProduced) return true;
            // A merge of any mission of the branch carries the ones below it.
            List<Mission> sharing = voyage == null ? new List<Mission> { mission } : await database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
            foreach (Mission member in sharing.Where(m => String.Equals(m.BranchName, mission.BranchName, StringComparison.Ordinal)))
            {
                EnumerationResult<MergeEntry> entries = await database.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = member.Id, MaxResults = 100 }, token).ConfigureAwait(false);
                if (entries.Objects.Any(e => e.Status == MergeStatusEnum.Landed)) return false;
            }

            return true;
        }
    }
}
