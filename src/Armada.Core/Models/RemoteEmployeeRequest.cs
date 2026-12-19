namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Add a remote employee (AG-4.13), or accept an announced one into the tree (AG-4.14).
    /// </summary>
    public class RemoteEmployeeRequest
    {
        /// <summary>
        /// Name. For A2A it defaults to the name on the Agent Card.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// What it does. For A2A it defaults to the description on the Agent Card.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// A2A or MCP.
        /// </summary>
        public RemoteProtocolEnum Protocol { get; set; } = RemoteProtocolEnum.A2A;

        /// <summary>
        /// For A2A, the base URL of the agent (its card is under /.well-known/agent-card.json); for MCP, the URL of the MCP
        /// endpoint.
        /// </summary>
        public string? Endpoint { get; set; } = null;

        /// <summary>
        /// For MCP, the tool to call.
        /// </summary>
        public string? McpTool { get; set; } = null;

        /// <summary>
        /// The secret of the vault that holds the credential to send to the agent.
        /// </summary>
        public string? CredentialSecretId { get; set; } = null;

        /// <summary>
        /// The duties it takes. A duty that changes a repository is refused: a remote employee returns reports and data.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum>? Duties { get; set; } = null;

        /// <summary>
        /// Its manager, or null for an employee a person owns.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;

        /// <summary>
        /// Why, for the audit.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
