namespace Armada.Server
{
    using System;

    /// <summary>
    /// Tracks launches that have started but have not yet completed HandleLaunchAgentAsync registration.
    /// This closes the race where a fast process can emit output or exit before the PID mapping is written.
    /// </summary>
    internal sealed class PendingLaunchInfo
    {
        /// <summary>Captain id.</summary>
        public string CaptainId { get; set; } = String.Empty;

        /// <summary>Mission id.</summary>
        public string MissionId { get; set; } = String.Empty;

        /// <summary>Run token of the launch, ended when its process ends; null when it has none.</summary>
        public string? RunTokenId { get; set; } = null;
    }
}
