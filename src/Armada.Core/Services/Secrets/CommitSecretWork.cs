namespace Armada.Core.Services.Secrets
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// The work whose commits are about to be pushed or merged. Its runs decide which secrets are looked for.
    /// </summary>
    public sealed class CommitSecretWork
    {
        /// <summary>Tenant.</summary>
        public string TenantId { get; set; } = "";

        /// <summary>User the work belongs to, or null.</summary>
        public string? UserId { get; set; } = null;

        /// <summary>Vessel.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>The mission that lands, or null. Without one, the runs of the whole vessel count.</summary>
        public Mission? Mission { get; set; } = null;

        /// <summary>What waits when nothing is pushed: mission, merge_entry, release or vessel.</summary>
        public string EntityType { get; set; } = "mission";

        /// <summary>Its identifier.</summary>
        public string EntityId { get; set; } = "";

        /// <summary>
        /// The work of a mission.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>The work.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public static CommitSecretWork Of(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            return new CommitSecretWork { TenantId = mission.TenantId ?? Constants.DefaultTenantId, UserId = mission.UserId, VesselId = mission.VesselId, Mission = mission, EntityId = mission.Id };
        }
    }
}
