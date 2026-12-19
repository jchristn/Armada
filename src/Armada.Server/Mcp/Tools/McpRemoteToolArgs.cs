namespace Armada.Server.Mcp.Tools
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Arguments of the tools of peers and remote employees (AG-4.24).
    /// </summary>
    public class McpRemoteToolArgs
    {
        /// <summary>
        /// A draft employee to accept, or the remote employee whose card is refreshed (emp_ prefix).
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Peer (apr_ prefix).
        /// </summary>
        public string? PeerId { get; set; } = null;

        /// <summary>
        /// Name of a new remote employee.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Description of a new remote employee.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// A2A or Mcp.
        /// </summary>
        public RemoteProtocolEnum? Protocol { get; set; } = null;

        /// <summary>
        /// The agent's endpoint.
        /// </summary>
        public string? Endpoint { get; set; } = null;

        /// <summary>
        /// For MCP, the tool that takes the work.
        /// </summary>
        public string? McpTool { get; set; } = null;

        /// <summary>
        /// Secret in the vault sent to the agent.
        /// </summary>
        public string? CredentialSecretId { get; set; } = null;

        /// <summary>
        /// Duties.
        /// </summary>
        public List<DutyEnum>? Duties { get; set; } = null;

        /// <summary>
        /// Manager.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
