namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Outcome of draining a runtime login (ML-2.19): the login stops accepting new missions (it becomes inactive) and
    /// the missions already running on it finish. While it is inactive, admission holds every new mission whose captains
    /// are all on it with the blocker <c>LoginInactive</c> (the one dispatcher re-evaluates it each pass). Sign-in,
    /// import, key rotation and delete can proceed once <see cref="Idle"/> is true. The call is idempotent: draining an
    /// inactive login changes nothing and reports the current state, so poll it until <see cref="Idle"/> is true.
    /// Reactivate the login with an update that sets Active to true. Not thread safe.
    /// </summary>
    public class RuntimeLoginDrainResult
    {
        /// <summary>
        /// Login identifier (rlg_ prefix).
        /// </summary>
        public string LoginId { get; set; } = "";

        /// <summary>
        /// Whether the login accepts new missions after the call. Always false after a drain.
        /// </summary>
        public bool Active { get; set; } = false;

        /// <summary>
        /// Missions still running on the login, at most <see cref="CollectionLimits.MaxLinkedIds"/>.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<string> RunningMissionIds { get; set; } = new List<string>();

        /// <summary>
        /// Number of missions still running on the login, counted in full even when <see cref="RunningMissionIds"/> is
        /// truncated. Minimum 0.
        /// </summary>
        public int RunningMissionCount
        {
            get => _RunningMissionCount;
            set => _RunningMissionCount = Math.Max(0, value);
        }

        /// <summary>
        /// True when no mission is running on the login.
        /// </summary>
        public bool Idle { get; set; } = true;

        /// <summary>
        /// Whether this call made the login inactive (false when it was already inactive).
        /// </summary>
        public bool Changed { get; set; } = false;

        /// <summary>
        /// Reason code new missions on the login are held with while it is inactive: <c>LoginInactive</c>.
        /// </summary>
        public string HoldReasonCode { get; set; } = UsageSelectionReasonCodes.LoginInactive;

        /// <summary>
        /// When the running missions were counted (UTC).
        /// </summary>
        public DateTime CheckedUtc { get; set; } = DateTime.UtcNow;

        private int _RunningMissionCount = 0;
    }
}
