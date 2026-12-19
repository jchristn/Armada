namespace Armada.Onboarding.Admiral
{
    using System;

    /// <summary>
    /// Tenant usage summary (2.0.0).
    /// </summary>
    public class TenantUsage
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Range start.
        /// </summary>
        public DateTime? FromUtc { get; set; } = null;

        /// <summary>
        /// Range end.
        /// </summary>
        public DateTime? ToUtc { get; set; } = null;

        /// <summary>
        /// Users.
        /// </summary>
        public long Users { get; set; } = 0;

        /// <summary>
        /// Captains.
        /// </summary>
        public long Captains { get; set; } = 0;

        /// <summary>
        /// Harbors.
        /// </summary>
        public long Harbors { get; set; } = 0;

        /// <summary>
        /// Connected Harbors.
        /// </summary>
        public long HarborsConnected { get; set; } = 0;

        /// <summary>
        /// Vessels.
        /// </summary>
        public long Vessels { get; set; } = 0;

        /// <summary>
        /// Employees besides the built-in ones, executives among them.
        /// </summary>
        public long Employees { get; set; } = 0;

        /// <summary>
        /// Executives besides the built-in one.
        /// </summary>
        public long Executives { get; set; } = 0;

        /// <summary>
        /// Fleets.
        /// </summary>
        public long Fleets { get; set; } = 0;

        /// <summary>
        /// Missions.
        /// </summary>
        public long MissionsTotal { get; set; } = 0;

        /// <summary>
        /// Missions in range.
        /// </summary>
        public long MissionsInRange { get; set; } = 0;

        /// <summary>
        /// Voyages.
        /// </summary>
        public long VoyagesTotal { get; set; } = 0;

        /// <summary>
        /// Voyages in range.
        /// </summary>
        public long VoyagesInRange { get; set; } = 0;

        /// <summary>
        /// Input tokens in range.
        /// </summary>
        public long InputTokensInRange { get; set; } = 0;

        /// <summary>
        /// Output tokens in range.
        /// </summary>
        public long OutputTokensInRange { get; set; } = 0;

        /// <summary>
        /// Bytes of artifacts stored now.
        /// </summary>
        public long ArtifactStorageBytes { get; set; } = 0;

        /// <summary>
        /// Bytes in scratch workspaces at their last measure.
        /// </summary>
        public long ScratchStorageBytes { get; set; } = 0;

        /// <summary>
        /// MCP tool servers the tenant registered.
        /// </summary>
        public long ToolServers { get; set; } = 0;

        /// <summary>
        /// Secrets in the tenant's vault, the ones whose value is on a Harbor included.
        /// </summary>
        public long Secrets { get; set; } = 0;

        /// <summary>
        /// Package registries.
        /// </summary>
        public long Registries { get; set; } = 0;

        /// <summary>
        /// Releases created in the range.
        /// </summary>
        public long ReleasesInRange { get; set; } = 0;

        /// <summary>
        /// Wakes of standing orders in range.
        /// </summary>
        public long WakesInRange { get; set; } = 0;

        /// <summary>
        /// Tasks from peers and tasks to remote agents in range.
        /// </summary>
        public long A2ATasksInRange { get; set; } = 0;
    }
}
