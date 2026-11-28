namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Outcome of draining a runtime login (ML-2.19): the login stops accepting new missions (it becomes inactive) and
    /// the missions already running on it finish. Sign-in, import, key rotation and delete can proceed once
    /// <see cref="Idle"/> is true. Reactivate the login with an update that sets Active to true. Not thread safe.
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
        /// True when no mission is running on the login.
        /// </summary>
        public bool Idle { get; set; } = true;
    }
}
