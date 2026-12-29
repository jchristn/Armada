namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using System.Text.Json.Nodes;

    /// <summary>
    /// Arguments for the conversation MCP tools (each tool reads the fields it documents).
    /// </summary>
    public class ConversationToolArgs : PagingArgs
    {
        #region Public-Members

        /// <summary>Conversation ID (ath_ prefix).</summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>Why a proposal is approved or denied.</summary>
        public string? Reason { get; set; } = null;

        /// <summary>ArgumentsBasis of the proposal as it was read, or null.</summary>
        public string? ArgumentsBasis { get; set; } = null;

        /// <summary>Action proposal ID.</summary>
        public string? ProposalId { get; set; } = null;

        /// <summary>Executive (emp_ prefix) to talk to, or null for the built-in one.</summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Folder (cfl_ prefix) to start a conversation in.
        /// </summary>
        public string? FolderId { get; set; } = null;

        /// <summary>Vessel the conversation is about; empty clears it on update.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>Objective the conversation is focused on; empty clears it on update.</summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>Whether the office may read the conversation.</summary>
        public bool? Shared { get; set; } = null;

        /// <summary>Command policy of the captain's own tools; empty clears it.</summary>
        public string? CliPermissionPolicy { get; set; } = null;

        /// <summary>Conversation title.</summary>
        public string? Title { get; set; } = null;

        /// <summary>Captain that answers in the conversation, or null for none.</summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>True to clear the conversation's captain on update.</summary>
        public bool? ClearCaptain { get; set; } = null;

        /// <summary>Harbor (hbr_ prefix) that runs the conversation's turns; empty clears it on update.</summary>
        public string? HarborId { get; set; } = null;

        /// <summary>Folder the captain runs in on the machine that runs the turn; empty clears it on update.</summary>
        public string? WorkingDirectory { get; set; } = null;

        /// <summary>Pin or unpin the conversation.</summary>
        public bool? Pinned { get; set; } = null;

        /// <summary>Archive or unarchive the conversation.</summary>
        public bool? Archived { get; set; } = null;

        /// <summary>Message text to send.</summary>
        public string? Content { get; set; } = null;

        /// <summary>Whether the captain's reasoning is shown in the reply.</summary>
        public bool? ShowThinking { get; set; } = null;

        /// <summary>Seconds to wait for the reply after sending (0 returns immediately; at most 600).</summary>
        public int? WaitSeconds { get; set; } = null;

        /// <summary>Quick action tool name.</summary>
        public string? ToolName { get; set; } = null;

        /// <summary>Quick action arguments.</summary>
        public JsonObject? Arguments { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationToolArgs()
        {
        }

        #endregion
    }
}
