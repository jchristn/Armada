namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Says whether the mission that other work waits for ended without its change landing. The stages of one voyage are not
    /// its subject: their pipeline settles them.
    /// </summary>
    internal static class EndedDependency
    {
        /// <summary>
        /// Why the change of a dependency will not land, or null while it still can.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="waiting">The mission that waits.</param>
        /// <param name="dependency">The mission it waits for, or null when it no longer exists.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason as a sentence, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or waiting is null.</exception>
        internal static async Task<string?> ReasonAsync(DatabaseDriver database, Mission waiting, Mission? dependency, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(waiting);
            if (String.IsNullOrEmpty(waiting.DependsOnMissionId)) return null;
            if (dependency == null) return "Mission " + waiting.DependsOnMissionId + " no longer exists.";
            if (!String.IsNullOrEmpty(dependency.VoyageId) && String.Equals(dependency.VoyageId, waiting.VoyageId, StringComparison.Ordinal)) return null;
            string title = "Mission '" + dependency.Title + "' (" + dependency.Id + ")";
            if (dependency.Status == MissionStatusEnum.Failed || dependency.Status == MissionStatusEnum.Cancelled) return title + " ended " + dependency.Status + ", so its change will not land.";
            if (dependency.Status != MissionStatusEnum.WorkProduced && dependency.Status != MissionStatusEnum.LandingFailed) return null;
            if (String.IsNullOrEmpty(dependency.VoyageId)) return dependency.Status == MissionStatusEnum.LandingFailed ? title + " could not land its change." : null;
            Voyage? voyage = await database.Voyages.ReadAsync(dependency.VoyageId, token).ConfigureAwait(false);
            return voyage != null && (voyage.Status == VoyageStatusEnum.Failed || voyage.Status == VoyageStatusEnum.Cancelled)
                ? title + " belongs to voyage " + voyage.Id + ", which ended " + voyage.Status + " before the change landed." : null;
        }
    }
}
