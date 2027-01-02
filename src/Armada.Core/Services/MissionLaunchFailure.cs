namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Consecutive failures to start a mission's captain, so assignment backs off instead of retrying every dispatch
    /// cycle, and the reason can be shown on the mission. Also holds how often in a row its dock could not be provisioned for
    /// one and the same cause. Stored as JSON: a field that an older row lacks keeps its default.
    /// </summary>
    public class MissionLaunchFailure
    {
        #region Public-Members

        /// <summary>
        /// Consecutive failed launches.
        /// </summary>
        public int Count { get; set; } = 0;

        /// <summary>
        /// Why the last launch failed.
        /// </summary>
        public string Reason { get; set; } = "";

        /// <summary>
        /// When the last launch failed (UTC).
        /// </summary>
        public DateTime LastUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Earliest time the mission is tried again (UTC).
        /// </summary>
        public DateTime NextAttemptUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Captains that failed to start this mission. Assignment prefers any other eligible idle captain, so one broken
        /// captain is not picked again and again for the same mission.
        /// </summary>
        public HashSet<string> FailedCaptainIds { get; set; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Cause of the last counted provisioning failure (step, Harbor, exception type and the message without its paths and
        /// ids), or null when none is counted.
        /// </summary>
        public string? ProvisionSignature { get; set; } = null;

        /// <summary>
        /// Consecutive provisioning failures with that cause.
        /// </summary>
        public int IdenticalProvisionFailures { get; set; } = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public MissionLaunchFailure()
        {
        }

        #endregion
    }
}
