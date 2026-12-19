namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Limits a plan grants a tenant. A null limit is unlimited.
    /// </summary>
    public class PlanEntitlements
    {
        /// <summary>
        /// Maximum users, or null for unlimited.
        /// </summary>
        public int? MaxUsers { get; set; } = null;

        /// <summary>
        /// Maximum captains, or null for unlimited.
        /// </summary>
        public int? MaxCaptains { get; set; } = null;

        /// <summary>
        /// Maximum Harbors, or null for unlimited.
        /// </summary>
        public int? MaxHarbors { get; set; } = null;

        /// <summary>
        /// Maximum vessels, or null for unlimited.
        /// </summary>
        public int? MaxVessels { get; set; } = null;

        /// <summary>
        /// Maximum employees besides the built-in ones, executives among them, or null for unlimited.
        /// </summary>
        public int? MaxEmployees { get; set; } = null;

        /// <summary>
        /// Maximum executives besides the built-in one, or null for unlimited.
        /// </summary>
        public int? MaxExecutives { get; set; } = null;

        /// <summary>
        /// Maximum concurrent missions, or null for unlimited.
        /// </summary>
        public int? MaxConcurrentMissions { get; set; } = null;

        /// <summary>
        /// Retention in days, or null for the Admiral's setting.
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
        /// Copy these limits.
        /// </summary>
        /// <returns>A new instance.</returns>
        public PlanEntitlements Clone()
        {
            return new PlanEntitlements
            {
                MaxUsers = MaxUsers,
                MaxCaptains = MaxCaptains,
                MaxHarbors = MaxHarbors,
                MaxVessels = MaxVessels,
                MaxEmployees = MaxEmployees,
                MaxExecutives = MaxExecutives,
                MaxConcurrentMissions = MaxConcurrentMissions,
                RetentionDays = RetentionDays,
                MaxArtifactStorageBytes = MaxArtifactStorageBytes,
                MaxScratchStorageBytes = MaxScratchStorageBytes,
                MaxToolServers = MaxToolServers,
                MaxSecrets = MaxSecrets,
                MaxRegistries = MaxRegistries,
                MaxStandingOrders = MaxStandingOrders,
                MaxWakesPerDay = MaxWakesPerDay,
                MaxTriggers = MaxTriggers
            };
        }
    }
}
