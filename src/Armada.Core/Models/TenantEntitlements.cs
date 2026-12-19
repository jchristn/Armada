namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What a tenant may use on a hosted Admiral (2.0.0). A null limit is unlimited; a tenant with no stored row has
    /// every limit null.
    /// </summary>
    public class TenantEntitlements
    {
        #region Public-Members

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId
        {
            get => _TenantId;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(TenantId));
                _TenantId = value;
            }
        }

        /// <summary>
        /// Name of the plan these limits come from, for display. At most 128 characters.
        /// </summary>
        public string? PlanName
        {
            get => _PlanName;
            set
            {
                if (value != null && value.Length > 128) throw new ArgumentOutOfRangeException(nameof(PlanName), "PlanName is at most 128 characters.");
                _PlanName = value;
            }
        }

        /// <summary>
        /// Most users, or null for unlimited.
        /// </summary>
        public int? MaxUsers { get => _MaxUsers; set => _MaxUsers = CheckLimit(value, nameof(MaxUsers)); }

        /// <summary>
        /// Most captains, or null for unlimited.
        /// </summary>
        public int? MaxCaptains { get => _MaxCaptains; set => _MaxCaptains = CheckLimit(value, nameof(MaxCaptains)); }

        /// <summary>
        /// Most registered Harbors, or null for unlimited.
        /// </summary>
        public int? MaxHarbors { get => _MaxHarbors; set => _MaxHarbors = CheckLimit(value, nameof(MaxHarbors)); }

        /// <summary>
        /// Most vessels, or null for unlimited.
        /// </summary>
        public int? MaxVessels { get => _MaxVessels; set => _MaxVessels = CheckLimit(value, nameof(MaxVessels)); }

        /// <summary>
        /// Most employees, or null for unlimited. The ones Armada creates for every tenant and retired ones do not count;
        /// executives do.
        /// </summary>
        public int? MaxEmployees { get => _MaxEmployees; set => _MaxEmployees = CheckLimit(value, nameof(MaxEmployees)); }

        /// <summary>
        /// Most executives, or null for unlimited. Counted as employees are.
        /// </summary>
        public int? MaxExecutives { get => _MaxExecutives; set => _MaxExecutives = CheckLimit(value, nameof(MaxExecutives)); }

        /// <summary>
        /// Most missions shadow runs may replay in 24 hours, or null for unlimited. A hosted tenant's shadow runs run only on
        /// its own Harbor, so the replays spend its captains and its plan's model allowance.
        /// </summary>
        public int? MaxShadowReplaysPerDay { get => _MaxShadowReplaysPerDay; set => _MaxShadowReplaysPerDay = CheckLimit(value, nameof(MaxShadowReplaysPerDay)); }

        /// <summary>
        /// Most peers that are not removed (AG-4.20). Null is unlimited.
        /// </summary>
        public int? MaxPeers { get => _MaxPeers; set => _MaxPeers = CheckLimit(value, nameof(MaxPeers)); }

        /// <summary>
        /// Most A2A tasks the tenant accepts from all its peers together in one hour (AG-4.20). Null is unlimited; each peer's own
        /// rate still applies.
        /// </summary>
        public int? MaxPeerTasksPerHour { get => _MaxPeerTasksPerHour; set => _MaxPeerTasksPerHour = CheckLimit(value, nameof(MaxPeerTasksPerHour)); }

        /// <summary>
        /// Most missions assigned or in progress at once, or null for unlimited.
        /// </summary>
        public int? MaxConcurrentMissions { get => _MaxConcurrentMissions; set => _MaxConcurrentMissions = CheckLimit(value, nameof(MaxConcurrentMissions)); }

        /// <summary>
        /// Most standing orders, or null for unlimited (AG-5.16).
        /// </summary>
        public int? MaxStandingOrders { get => _MaxStandingOrders; set => _MaxStandingOrders = CheckLimit(value, nameof(MaxStandingOrders)); }

        /// <summary>
        /// Most wakes a day, over all standing orders and triggers, or null for unlimited (AG-5.16).
        /// </summary>
        public int? MaxWakesPerDay { get => _MaxWakesPerDay; set => _MaxWakesPerDay = CheckLimit(value, nameof(MaxWakesPerDay)); }

        /// <summary>
        /// Most triggers, or null for unlimited (AG-5.16).
        /// </summary>
        public int? MaxTriggers { get => _MaxTriggers; set => _MaxTriggers = CheckLimit(value, nameof(MaxTriggers)); }

        /// <summary>
        /// Most days the tenant's missions, voyages, events and black box records are kept, or null for the server's
        /// retention. Never longer than the server's.
        /// </summary>
        public int? RetentionDays
        {
            get => _RetentionDays;
            set
            {
                if (value.HasValue && (value.Value < 1 || value.Value > 3650)) throw new ArgumentOutOfRangeException(nameof(RetentionDays), "RetentionDays is 1 to 3650, or null.");
                _RetentionDays = value;
            }
        }

        /// <summary>
        /// Most bytes the tenant's artifacts may hold together, or null for unlimited (AG-6.17). Uploads count against it as
        /// they are stored.
        /// </summary>
        public long? MaxArtifactStorageBytes { get => _MaxArtifactStorageBytes; set => _MaxArtifactStorageBytes = CheckBytes(value, nameof(MaxArtifactStorageBytes)); }

        /// <summary>
        /// Most bytes the tenant's scratch workspaces may hold together, as last measured, or null for unlimited (AG-6.17).
        /// </summary>
        public long? MaxScratchStorageBytes { get => _MaxScratchStorageBytes; set => _MaxScratchStorageBytes = CheckBytes(value, nameof(MaxScratchStorageBytes)); }

        /// <summary>
        /// Most registered tool servers, or null for unlimited (AG-6.17, read by AG-6.10).
        /// </summary>
        public int? MaxToolServers { get => _MaxToolServers; set => _MaxToolServers = CheckLimit(value, nameof(MaxToolServers)); }

        /// <summary>
        /// Most days the tenant's findings are kept once settled, or null for the server's retention. Never longer than the
        /// server's.
        /// </summary>
        public int? FindingRetentionDays { get => _FindingRetentionDays; set => _FindingRetentionDays = CheckDays(value, nameof(FindingRetentionDays)); }

        /// <summary>
        /// Most days the tenant's messages between employees are kept, or null for the server's retention. Never longer than
        /// the server's.
        /// </summary>
        public int? MessageRetentionDays { get => _MessageRetentionDays; set => _MessageRetentionDays = CheckDays(value, nameof(MessageRetentionDays)); }

        /// <summary>
        /// Most secrets in the tenant's vault, wherever their values are. Null is unlimited.
        /// </summary>
        public int? MaxSecrets { get => _MaxSecrets; set => _MaxSecrets = CheckLimit(value, nameof(MaxSecrets)); }

        /// <summary>
        /// Most package registries. Null is unlimited.
        /// </summary>
        public int? MaxRegistries { get => _MaxRegistries; set => _MaxRegistries = CheckLimit(value, nameof(MaxRegistries)); }

        /// <summary>
        /// Last update timestamp in UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private string _TenantId = "unknown";
        private string? _PlanName = null;
        private int? _MaxUsers = null;
        private int? _MaxCaptains = null;
        private int? _MaxHarbors = null;
        private int? _MaxVessels = null;
        private int? _MaxEmployees = null;
        private int? _MaxExecutives = null;
        private int? _MaxShadowReplaysPerDay = null;
        private int? _MaxPeers = null;
        private int? _MaxPeerTasksPerHour = null;
        private int? _MaxConcurrentMissions = null;
        private int? _MaxStandingOrders = null;
        private int? _MaxWakesPerDay = null;
        private int? _MaxTriggers = null;
        private int? _RetentionDays = null;
        private long? _MaxArtifactStorageBytes = null;
        private long? _MaxScratchStorageBytes = null;
        private int? _MaxToolServers = null;
        private int? _FindingRetentionDays = null;
        private int? _MessageRetentionDays = null;
        private int? _MaxSecrets = null;
        private int? _MaxRegistries = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with no limits.
        /// </summary>
        public TenantEntitlements()
        {
        }

        /// <summary>
        /// Instantiate for a tenant with no limits.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <exception cref="ArgumentNullException">The tenant id is empty.</exception>
        public TenantEntitlements(string tenantId)
        {
            TenantId = tenantId;
        }

        #endregion

        #region Private-Methods

        private static int? CheckDays(int? value, string name)
        {
            if (value.HasValue && (value.Value < 1 || value.Value > 3650)) throw new ArgumentOutOfRangeException(name, name + " is 1 to 3650, or null.");
            return value;
        }

        private static int? CheckLimit(int? value, string name)
        {
            if (value.HasValue && (value.Value < 0 || value.Value > 1000000)) throw new ArgumentOutOfRangeException(name, name + " is 0 to 1000000, or null for unlimited.");
            return value;
        }

        private static long? CheckBytes(long? value, string name)
        {
            if (value.HasValue && value.Value < 0) throw new ArgumentOutOfRangeException(name, name + " is 0 or more bytes, or null for unlimited.");
            return value;
        }

        #endregion
    }
}
