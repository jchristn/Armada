namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Data carried by a runtime login error response: a stable code and the ids that explain it (bound captains for
    /// RuntimeLoginInUse, running missions for RuntimeLoginBusy). Not thread safe.
    /// </summary>
    public class RuntimeLoginErrorDetail
    {
        /// <summary>
        /// Stable error code: RuntimeLoginInUse, RuntimeLoginBusy, RuntimeLoginMismatch, RuntimeLoginConflict,
        /// RuntimeLoginUnavailable or RuntimeLoginOperationsUnavailable.
        /// </summary>
        public string Code { get; set; } = "";

        /// <summary>
        /// Login the error is about, or null.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// Mismatch reason for RuntimeLoginMismatch, or null.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Captains bound to the login, for RuntimeLoginInUse.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<string> CaptainIds { get; set; } = new List<string>();

        /// <summary>
        /// Missions running on the login, for RuntimeLoginBusy.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<string> RunningMissionIds { get; set; } = new List<string>();
    }
}
