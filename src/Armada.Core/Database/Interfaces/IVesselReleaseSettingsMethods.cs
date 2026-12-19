namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// How vessels are released, and the versions people let objectives write (AG-8.11).
    /// </summary>
    public interface IVesselReleaseSettingsMethods
    {
        /// <summary>
        /// Read the release settings of a vessel with its version locations.
        /// </summary>
        /// <param name="vesselId">The vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The settings, or null when none were saved.</returns>
        Task<VesselReleaseSettings?> ReadAsync(string vesselId, CancellationToken token = default);

        /// <summary>
        /// Add or replace the release settings of a vessel with its version locations.
        /// </summary>
        /// <param name="settings">The settings.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored settings.</returns>
        Task<VesselReleaseSettings> SaveAsync(VesselReleaseSettings settings, CancellationToken token = default);

        /// <summary>
        /// The versions the work of an objective may write.
        /// </summary>
        /// <param name="objectiveId">The objective.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approvals.</returns>
        Task<List<ObjectiveVersionApproval>> EnumerateObjectiveVersionsAsync(string objectiveId, CancellationToken token = default);

        /// <summary>
        /// Let the work of an objective write a version.
        /// </summary>
        /// <param name="approval">The approval.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored approval.</returns>
        Task<ObjectiveVersionApproval> SaveObjectiveVersionAsync(ObjectiveVersionApproval approval, CancellationToken token = default);

        /// <summary>
        /// Take a version back from an objective.
        /// </summary>
        /// <param name="objectiveId">The objective.</param>
        /// <param name="version">The version.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was there.</returns>
        Task<bool> DeleteObjectiveVersionAsync(string objectiveId, string version, CancellationToken token = default);
    }
}
