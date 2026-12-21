namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Finished work that landing mode None left for a person. The mark is stored when the work is produced and each time a
    /// landing starts, so a mode that is changed afterwards does not make recovery take the work for a lost landing. It ends when
    /// somebody lands the work under another mode. Work from before the mark existed has none.
    /// </summary>
    public static class ParkedWork
    {
        private static readonly TimeSpan _Kept = TimeSpan.FromDays(3650);

        /// <summary>
        /// Store what the landing mode decided for finished work: a mark for None, no mark for a mode that lands. A failure is
        /// thrown, because work without its mark could be landed later.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="missionId">Mission id.</param>
        /// <param name="mode">The configured landing mode now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">database or missionId is null.</exception>
        public static async Task RecordAsync(DatabaseDriver database, string missionId, LandingModeEnum mode, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(missionId);
            if (mode != LandingModeEnum.None)
            {
                await database.RecoveryState.DeleteAsync(RecoveryStateKinds.ParkedWork, missionId, token).ConfigureAwait(false);
                return;
            }

            DateTime now = DateTime.UtcNow;
            await database.RecoveryState.UpsertAsync(new RecoveryStateEntry
            {
                Kind = RecoveryStateKinds.ParkedWork,
                Key = missionId,
                PayloadJson = JsonSerializer.Serialize(new ParkedWorkMark { ParkedUtc = now }),
                ExpiresUtc = now.Add(_Kept),
                LastUpdateUtc = now
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether finished work waits for a person, whatever the landing mode is now.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the work is WorkProduced and marked.</returns>
        /// <exception cref="ArgumentNullException">database or mission is null.</exception>
        public static async Task<bool> IsParkedAsync(DatabaseDriver database, Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(mission);
            return mission.Status == MissionStatusEnum.WorkProduced
                && await database.RecoveryState.ReadAsync(RecoveryStateKinds.ParkedWork, mission.Id, token).ConfigureAwait(false) != null;
        }

        /// <summary>
        /// Delete the marks of missions that are Complete, Cancelled or gone.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="workProduced">Missions known to be WorkProduced, which keep their marks.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were deleted.</returns>
        /// <exception cref="ArgumentNullException">database or workProduced is null.</exception>
        internal static async Task<int> ForgetEndedAsync(DatabaseDriver database, IEnumerable<Mission> workProduced, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(workProduced);
            HashSet<string> waiting = workProduced.Select(m => m.Id).ToHashSet(StringComparer.Ordinal);
            int deleted = 0;
            List<RecoveryStateEntry> marks = await database.RecoveryState.EnumerateAsync(RecoveryStateKinds.ParkedWork, token).ConfigureAwait(false);
            foreach (string missionId in marks.Select(m => m.Key).Where(id => !waiting.Contains(id)))
            {
                Mission? mission = await database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
                if (mission != null && mission.Status != MissionStatusEnum.Complete && mission.Status != MissionStatusEnum.Cancelled) continue;
                await database.RecoveryState.DeleteAsync(RecoveryStateKinds.ParkedWork, missionId, token).ConfigureAwait(false);
                deleted++;
            }

            return deleted;
        }
    }
}
