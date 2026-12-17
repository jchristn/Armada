namespace Armada.Server.Responses
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// Health and identity of the Admiral. Readable without a credential.
    /// </summary>
    public class ServerHealth
    {
        /// <summary>
        /// Always healthy when the server answers.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// Time of the answer, in UTC.
        /// </summary>
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Start of the server, in UTC.
        /// </summary>
        public DateTime StartUtc { get; set; }

        /// <summary>
        /// Time since the start, as days.hours:minutes:seconds.
        /// </summary>
        public string Uptime { get; set; } = "";

        /// <summary>
        /// Product version.
        /// </summary>
        public string Version { get; set; } = "";

        /// <summary>
        /// Version of the API contract.
        /// </summary>
        public string ContractVersion { get; set; } = "";

        /// <summary>
        /// Informational version of the build.
        /// </summary>
        public string BuildVersion { get; set; } = "";

        /// <summary>
        /// Commit of the build, when known.
        /// </summary>
        public string? CommitHash { get; set; } = null;

        /// <summary>
        /// Listening ports.
        /// </summary>
        public HealthPorts Ports { get; set; } = new HealthPorts();

        /// <summary>
        /// State of the remote tunnel.
        /// </summary>
        public RemoteTunnelStatus RemoteTunnel { get; set; } = new RemoteTunnelStatus();

        /// <summary>
        /// Runtime logins that need attention, or null when they could not be read.
        /// </summary>
        public RuntimeLoginHealth? RuntimeLogins { get; set; } = null;

        /// <summary>
        /// True when the Admiral runs in hosted mode.
        /// </summary>
        public bool HostedMode { get; set; } = false;

        /// <summary>
        /// Address of the portal, when set.
        /// </summary>
        public string? PortalUrl { get; set; } = null;
    }
}
