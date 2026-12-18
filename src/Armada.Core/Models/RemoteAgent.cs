namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What Armada knows of the agent behind a remote employee (AG-4.13): how to reach it, the Agent Card a person accepted,
    /// a changed card waiting for a person, and the announcement that made it, if a peer announced it (AG-4.14). The
    /// credential is a secret of the vault, named here by id; its value is never stored here or sent anywhere but the agent.
    /// </summary>
    public class RemoteAgent
    {
        /// <summary>
        /// The remote employee (emp_ prefix).
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// A2A or MCP.
        /// </summary>
        public RemoteProtocolEnum Protocol { get; set; } = RemoteProtocolEnum.A2A;

        /// <summary>
        /// For A2A, the base URL its Agent Card is fetched under; for MCP, the URL of its MCP endpoint.
        /// </summary>
        public string Endpoint { get; set; } = String.Empty;

        /// <summary>
        /// For MCP, the tool that is called.
        /// </summary>
        public string? McpTool { get; set; } = null;

        /// <summary>
        /// The secret of the vault that holds the credential Armada sends to the agent, or null when it needs none.
        /// </summary>
        public string? CredentialSecretId { get; set; } = null;

        /// <summary>
        /// Whether it takes work.
        /// </summary>
        public RemoteAgentStateEnum State { get; set; } = RemoteAgentStateEnum.Available;

        /// <summary>
        /// The accepted Agent Card, as the agent served it.
        /// </summary>
        public string? CardJson { get; set; } = null;

        /// <summary>
        /// Entity tag of the accepted card, sent on a refresh.
        /// </summary>
        public string? CardETag { get; set; } = null;

        /// <summary>
        /// Whether the accepted card carries a signature.
        /// </summary>
        public bool CardSigned { get; set; } = false;

        /// <summary>
        /// Whether a signature of the accepted card was verified with a trusted key.
        /// </summary>
        public bool CardVerified { get; set; } = false;

        /// <summary>
        /// What the last check of a card found, for people.
        /// </summary>
        public string? CardNote { get; set; } = null;

        /// <summary>
        /// A changed card that a person has not accepted yet.
        /// </summary>
        public string? PendingCardJson { get; set; } = null;

        /// <summary>
        /// Whether a signature of the pending card was verified.
        /// </summary>
        public bool PendingCardVerified { get; set; } = false;

        /// <summary>
        /// When a card was last fetched.
        /// </summary>
        public DateTime? CardFetchedUtc { get; set; } = null;

        /// <summary>
        /// When the card is fetched next.
        /// </summary>
        public DateTime? CardRefreshUtc { get; set; } = null;

        /// <summary>
        /// The peer that announced it (apr_ prefix), or null when a person or an executive added it.
        /// </summary>
        public string? AnnouncedByPeerId { get; set; } = null;

        /// <summary>
        /// When its announcement lapses unless renewed. Null when it was not announced.
        /// </summary>
        public DateTime? AnnouncementExpiresUtc { get; set; } = null;

        /// <summary>
        /// When a person or an executive accepted it into a tree. Null for an announced agent nobody accepted yet.
        /// </summary>
        public DateTime? AcceptedUtc { get; set; } = null;

        /// <summary>
        /// The last failure to reach it.
        /// </summary>
        public string? LastError { get; set; } = null;

        /// <summary>
        /// Created.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
