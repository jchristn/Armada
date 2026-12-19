namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// The peer.changed event: a peer was registered, changed or removed, or the agent of a remote employee changed.
    /// </summary>
    public class A2APeerChange
    {
        /// <summary>
        /// Event type.
        /// </summary>
        public const string EventType = "peer.changed";

        /// <summary>
        /// The peer (apr_) or the remote employee (emp_) that changed.
        /// </summary>
        public string Id { get; set; } = String.Empty;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// What changed: registered, changed or removed for a peer; added, announced, accepted, expired, card_changed, card_accepted, available or unavailable for a remote employee.
        /// </summary>
        public string Change { get; set; } = String.Empty;

        /// <summary>
        /// The state of the peer, when a peer changed.
        /// </summary>
        public A2APeerStateEnum? PeerState { get; set; } = null;

        /// <summary>
        /// The state of the agent, when a remote employee changed.
        /// </summary>
        public RemoteAgentStateEnum? AgentState { get; set; } = null;
    }
}
