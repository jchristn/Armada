namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// How a task record is reached over A2A (AG-4.7): the protocol's task id, the agent and principal it belongs to, and the
    /// state the protocol last announced. The task record stays the one source of what happened.
    /// </summary>
    public class A2ATaskBinding
    {
        #region Public-Members

        /// <summary>
        /// The task record (tsk_).
        /// </summary>
        public string TaskId { get; set; } = String.Empty;

        /// <summary>
        /// The task id the A2A caller uses.
        /// </summary>
        public string ProtocolTaskId { get; set; } = String.Empty;

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The agent the task was sent to: the tenant id and the employee's handle, joined by a slash.
        /// </summary>
        public string AgentId { get; set; } = String.Empty;

        /// <summary>
        /// The authenticated principal that made the task, or null for one made without a credential.
        /// </summary>
        public string? Principal { get; set; } = null;

        /// <summary>
        /// The A2A context id.
        /// </summary>
        public string ContextId { get; set; } = String.Empty;

        /// <summary>
        /// The binding the task arrived on: jsonrpc, http+json or in-process.
        /// </summary>
        public string? Binding { get; set; } = null;

        /// <summary>
        /// The state the protocol last announced for the task.
        /// </summary>
        public AgentTaskStateEnum ProtocolState { get; set; } = AgentTaskStateEnum.Submitted;

        /// <summary>
        /// The proposal the task waits on (prp_), or null.
        /// </summary>
        public string? ProposalId { get; set; } = null;

        /// <summary>
        /// What the protocol shows of the task besides its state (its metadata and its last status message), as JSON, or null.
        /// </summary>
        public string? Metadata { get; set; } = null;

        /// <summary>
        /// When it was made.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
