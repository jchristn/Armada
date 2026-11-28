namespace Armada.Core.Services
{
    using System.Collections.Generic;

    /// <summary>
    /// What <see cref="RuntimeLoginCaptainGate"/> changed for one login. Not thread safe.
    /// </summary>
    public sealed class RuntimeLoginGateResult
    {
        /// <summary>
        /// The login.
        /// </summary>
        public string LoginId { get; set; } = "";

        /// <summary>
        /// Captains quarantined because the login is signed out.
        /// </summary>
        public List<string> QuarantinedCaptainIds { get; } = new List<string>();

        /// <summary>
        /// Captains released because the login verified again.
        /// </summary>
        public List<string> ReleasedCaptainIds { get; } = new List<string>();

        /// <summary>
        /// Working captains left alone; they are held when they next go idle and the login is verified again.
        /// </summary>
        public List<string> SkippedBusyCaptainIds { get; } = new List<string>();

        /// <summary>
        /// Whether anything changed.
        /// </summary>
        public bool Changed => QuarantinedCaptainIds.Count > 0 || ReleasedCaptainIds.Count > 0;
    }
}
