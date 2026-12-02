namespace Armada.Core.Services.Hosting
{
    /// <summary>
    /// The host services an <see cref="AdmiralService"/> is constructed with (R17-3.1). Each is optional: a missing one
    /// behaves as before 1.7.0 when its hook was unset (processes are not tracked, landings are not reconciled, nothing
    /// is announced, logins are not re-checked, no tunnel is reported).
    /// </summary>
    public sealed class AdmiralHosts
    {
        #region Public-Members

        /// <summary>
        /// What the health check asks about running agent processes, or null.
        /// </summary>
        public IAgentProcessMonitor? Processes { get; set; } = null;

        /// <summary>
        /// Pull request reconciliation, the landing sweep and landing resume, or null.
        /// </summary>
        public ILandingHost? Landing { get; set; } = null;

        /// <summary>
        /// Voyage completion, escalation and concurrency announcements, or null.
        /// </summary>
        public IAdmiralNotifications? Notifications { get; set; } = null;

        /// <summary>
        /// Runtime login verification after a failed launch, or null.
        /// </summary>
        public ICaptainLoginVerifier? LoginVerifier { get; set; } = null;

        /// <summary>
        /// Remote tunnel status, or null.
        /// </summary>
        public IRemoteTunnelStatusSource? RemoteTunnel { get; set; } = null;

        #endregion
    }
}
