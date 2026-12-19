namespace Armada.Core.Models
{
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Aggregate status summary across all active work.
    /// </summary>
    public class ArmadaStatus
    {
        #region Public-Members

        /// <summary>
        /// Total number of registered captains.
        /// </summary>
        public int TotalCaptains { get; set; } = 0;

        /// <summary>
        /// Whether this Admiral runs in hosted mode (2.0.0), shared by unrelated tenants.
        /// </summary>
        public bool HostedMode { get; set; } = false;

        /// <summary>
        /// Number of idle captains.
        /// </summary>
        public int IdleCaptains { get; set; } = 0;

        /// <summary>
        /// Number of working captains.
        /// </summary>
        public int WorkingCaptains { get; set; } = 0;

        /// <summary>
        /// Number of stalled captains.
        /// </summary>
        public int StalledCaptains { get; set; } = 0;

        /// <summary>
        /// Total number of active (Open or InProgress) voyages. The voyages themselves, with progress, are read one page
        /// at a time from POST /api/v1/voyages/progress/enumerate (MCP list_voyage_progress).
        /// </summary>
        public int ActiveVoyages { get; set; } = 0;

        /// <summary>
        /// Number of InProgress voyages.
        /// </summary>
        public int InProgressVoyages { get; set; } = 0;

        /// <summary>
        /// Number of Open voyages (created, no mission assigned yet).
        /// </summary>
        public int OpenVoyages { get; set; } = 0;

        /// <summary>
        /// Number of events in <see cref="RecentEvents"/> at most.
        /// </summary>
        public const int RecentEventCount = 10;

        /// <summary>
        /// Cumulative number of dispatch attempts deferred because the host was under memory pressure
        /// (the resource-pressure admission gate declined to launch a captain).
        /// </summary>
        public long MemoryPressureDeferrals { get; set; } = 0;

        /// <summary>
        /// Missions grouped by status.
        /// </summary>
        [CollectionBound(VoyageProgress.MaxStatusEntries, Reason = "At most one entry per MissionStatusEnum value")]
        public Dictionary<string, int> MissionsByStatus
        {
            get => _MissionsByStatus;
            set => _MissionsByStatus = value ?? new Dictionary<string, int>();
        }

        /// <summary>
        /// Recent events: the newest <see cref="RecentEventCount"/>.
        /// </summary>
        [CollectionBound(RecentEventCount, Reason = "The status snapshot reads the newest RecentEventCount events")]
        public List<ArmadaEvent> RecentEvents
        {
            get => _RecentEvents;
            set => _RecentEvents = value ?? new List<ArmadaEvent>();
        }

        /// <summary>
        /// Timestamp of this status snapshot.
        /// </summary>
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Remote tunnel connectivity status.
        /// </summary>
        public RemoteTunnelStatus RemoteTunnel
        {
            get => _RemoteTunnel;
            set => _RemoteTunnel = value ?? new RemoteTunnelStatus();
        }

        #endregion

        #region Private-Members

        private Dictionary<string, int> _MissionsByStatus = new Dictionary<string, int>();
        private List<ArmadaEvent> _RecentEvents = new List<ArmadaEvent>();
        private RemoteTunnelStatus _RemoteTunnel = new RemoteTunnelStatus();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ArmadaStatus()
        {
        }

        #endregion
    }
}
