namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What a tenant has and used (2.0.0), returned by GET /api/v1/tenants/{id}/usage. Range counts cover
    /// [FromUtc, ToUtc).
    /// </summary>
    public class TenantUsageSummary
    {
        /// <summary>Tenant id.</summary>
        public string TenantId { get; set; } = "";

        /// <summary>Start of the range, in UTC.</summary>
        public DateTime FromUtc { get; set; } = DateTime.UtcNow;

        /// <summary>End of the range (exclusive), in UTC.</summary>
        public DateTime ToUtc { get; set; } = DateTime.UtcNow;

        /// <summary>Users now.</summary>
        public long Users { get; set; } = 0;

        /// <summary>Captains now.</summary>
        public long Captains { get; set; } = 0;

        /// <summary>Registered Harbors now.</summary>
        public long Harbors { get; set; } = 0;

        /// <summary>Harbors connected now.</summary>
        public long HarborsConnected { get; set; } = 0;

        /// <summary>Vessels now.</summary>
        public long Vessels { get; set; } = 0;

        /// <summary>Fleets now.</summary>
        public long Fleets { get; set; } = 0;

        /// <summary>Employees now, executives among them. Built-in and retired ones are not counted.</summary>
        public long Employees { get; set; } = 0;

        /// <summary>Executives now. Built-in and retired ones are not counted.</summary>
        public long Executives { get; set; } = 0;

        /// <summary>Missions ever kept.</summary>
        public long MissionsTotal { get; set; } = 0;

        /// <summary>Missions created in the range.</summary>
        public long MissionsInRange { get; set; } = 0;

        /// <summary>Voyages ever kept.</summary>
        public long VoyagesTotal { get; set; } = 0;

        /// <summary>Voyages created in the range.</summary>
        public long VoyagesInRange { get; set; } = 0;

        /// <summary>Input tokens recorded in the range.</summary>
        public long InputTokensInRange { get; set; } = 0;

        /// <summary>Output tokens recorded in the range.</summary>
        public long OutputTokensInRange { get; set; } = 0;

        /// <summary>
        /// Bytes of artifacts stored now (AG-6.17); the entitlement is MaxArtifactStorageBytes.
        /// </summary>
        public long ArtifactStorageBytes { get; set; } = 0;

        /// <summary>
        /// Bytes in scratch workspaces at their last measure (AG-6.17); the entitlement is MaxScratchStorageBytes.
        /// </summary>
        public long ScratchStorageBytes { get; set; } = 0;

        /// <summary>MCP tool servers the tenant registered.</summary>
        public long ToolServers { get; set; } = 0;

        /// <summary>Secrets in the tenant's vault, the ones whose value is on a Harbor included.</summary>
        public long Secrets { get; set; } = 0;

        /// <summary>Package registries.</summary>
        public long Registries { get; set; } = 0;

        /// <summary>Releases created in the range.</summary>
        public long ReleasesInRange { get; set; } = 0;

        /// <summary>
        /// Wakes of standing orders created in the range.
        /// </summary>
        public long WakesInRange { get; set; } = 0;

        /// <summary>
        /// Tasks from peers and tasks to remote agents created in the range.
        /// </summary>
        public long A2ATasksInRange { get; set; } = 0;
    }
}
