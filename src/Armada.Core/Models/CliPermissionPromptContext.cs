namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Who is asking for a CLI permission: the session the captain runs in (an Ask turn or a mission), resolved by the
    /// Admiral from the captain's scoped MCP token, never from the captain's own arguments.
    /// </summary>
    public class CliPermissionPromptContext
    {
        #region Public-Members

        /// <summary>
        /// Tenant of the conversation or mission.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Owner of the conversation or mission.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Captain.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Captain runtime.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// Mission, or null for an Ask turn.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Voyage of the mission, or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Vessel of the mission, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Conversation, or null for a mission.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Working directory relative path rules resolve against (the mission dock), or null.
        /// </summary>
        public string? WorkingDirectory { get; set; } = null;

        /// <summary>
        /// Employee the run is for, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Executive whose organization the run belongs to, or null for work a person dispatched directly.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public CliPermissionPromptContext()
        {
        }

        #endregion
    }
}
