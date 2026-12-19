namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Reads a mission as the run that the delivery planner judges (AG-8.5).
    /// </summary>
    public static class SecretRunReader
    {
        /// <summary>
        /// Describe a mission.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="release">Names the registry it publishes to, or null.</param>
        /// <param name="mission">Mission.</param>
        /// <param name="harborId">The Harbor it runs on, or null for the Admiral's host.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The run.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static async Task<SecretRun> ReadAsync(DatabaseDriver database, IReleaseSecretGate? release, Mission mission, string? harborId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(mission);
            Voyage? voyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
            return new SecretRun
            {
                TenantId = mission.TenantId ?? Constants.DefaultTenantId,
                Kind = SecretRunKindEnum.Mission,
                RunId = mission.Id,
                MissionId = mission.Id,
                EmployeeId = mission.EmployeeId,
                Duty = DutyResolver.Of(mission),
                VesselId = mission.VesselId ?? (release == null ? null : await release.ReadVesselAsync(mission, token).ConfigureAwait(false)),
                RegistryId = release == null ? null : await release.ReadRegistryAsync(mission, token).ConfigureAwait(false),
                HarborId = harborId,
                Shadow = ShadowRuns.IsShadow(voyage)
            };
        }
    }
}
