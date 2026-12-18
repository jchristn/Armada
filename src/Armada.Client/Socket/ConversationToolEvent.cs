namespace Armada.Client.Socket
{
    using System;

    /// <summary>
    /// Payload of conversation.tool: a tool call started or completed during a turn.
    /// </summary>
    public class ConversationToolEvent
    {
        #region Public-Members

        /// <summary>
        /// Conversation id.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Turn id.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Tool call phase, or null when absent.
        /// </summary>
        public ToolCallPhaseEnum? Phase { get; set; } = null;

        /// <summary>
        /// Tool call id.
        /// </summary>
        public string? Id { get; set; } = null;

        /// <summary>
        /// Tool name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Arguments.
        /// </summary>
        public System.Text.Json.Nodes.JsonNode? Arguments { get; set; } = null;

        /// <summary>
        /// Outcome when completed.
        /// </summary>
        public bool? Ok { get; set; } = null;

        /// <summary>
        /// Duration when completed.
        /// </summary>
        public double? ElapsedMs { get; set; } = null;

        /// <summary>
        /// Result when completed.
        /// </summary>
        public System.Text.Json.Nodes.JsonNode? Result { get; set; } = null;

        /// <summary>
        /// True when the CLI refused the call because the turn's CLI tool permission policy did not grant it, or null
        /// when unknown.
        /// </summary>
        public bool? PermissionDenied { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationToolEvent()
        {
        }

        #endregion
    }
}
