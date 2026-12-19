namespace Armada.Onboarding.Admiral
{
    using System;

    /// <summary>
    /// TenantEntitlements (2.0.0). Null limits are unlimited.
    /// </summary>
    public class TenantEntitlements
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Plan name.
        /// </summary>
        public string? PlanName { get; set; } = null;

        /// <summary>
        /// Users.
        /// </summary>
        public int? MaxUsers { get; set; } = null;

        /// <summary>
        /// Captains.
        /// </summary>
        public int? MaxCaptains { get; set; } = null;

        /// <summary>
        /// Harbors.
        /// </summary>
        public int? MaxHarbors { get; set; } = null;

        /// <summary>
        /// Vessels.
        /// </summary>
        public int? MaxVessels { get; set; } = null;

        /// <summary>
        /// Employees besides the built-in ones, executives among them.
        /// </summary>
        public int? MaxEmployees { get; set; } = null;

        /// <summary>
        /// Executives besides the built-in one.
        /// </summary>
        public int? MaxExecutives { get; set; } = null;

        /// <summary>
        /// Missions shadow runs may replay in 24 hours.
        /// </summary>
        public int? MaxShadowReplaysPerDay { get; set; } = null;

        /// <summary>
        /// Days findings are kept once settled.
        /// </summary>
        public int? FindingRetentionDays { get; set; } = null;

        /// <summary>
        /// Days messages between employees are kept.
        /// </summary>
        public int? MessageRetentionDays { get; set; } = null;

        /// <summary>
        /// Peers that are not removed (AG-4.20).
        /// </summary>
        public int? MaxPeers { get; set; } = null;

        /// <summary>
        /// Tasks all the tenant's peers may send in an hour (AG-4.20).
        /// </summary>
        public int? MaxPeerTasksPerHour { get; set; } = null;

        /// <summary>
        /// Concurrent missions.
        /// </summary>
        public int? MaxConcurrentMissions { get; set; } = null;

        /// <summary>
        /// Retention days.
        /// </summary>
        public int? RetentionDays { get; set; } = null;

        /// <summary>
        /// Bytes of artifacts the tenant may store (AG-6.17), or null for unlimited.
        /// </summary>
        public long? MaxArtifactStorageBytes { get; set; } = null;

        /// <summary>
        /// Bytes the tenant's scratch workspaces may hold, or null for unlimited.
        /// </summary>
        public long? MaxScratchStorageBytes { get; set; } = null;

        /// <summary>
        /// Tool servers the tenant may register, or null for unlimited.
        /// </summary>
        public int? MaxToolServers { get; set; } = null;

        /// <summary>
        /// Most secrets in the tenant's vault, or null for unlimited.
        /// </summary>
        public int? MaxSecrets { get; set; } = null;

        /// <summary>
        /// Most package registries, or null for unlimited.
        /// </summary>
        public int? MaxRegistries { get; set; } = null;

        /// <summary>
        /// Most standing orders in force at once; null is no limit.
        /// </summary>
        public int? MaxStandingOrders { get; set; } = null;

        /// <summary>
        /// Most wakes in a day; null is no limit.
        /// </summary>
        public int? MaxWakesPerDay { get; set; } = null;

        /// <summary>
        /// Most triggers; null is no limit.
        /// </summary>
        public int? MaxTriggers { get; set; } = null;

        /// <summary>
        /// Last update.
        /// </summary>
        public DateTime? LastUpdateUtc { get; set; } = null;
    }
}
