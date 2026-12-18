namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a proposal came from.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ProposalSourceEnum
    {
        /// <summary>
        /// Proposed by the conversation's captain through a conversation-scoped MCP tool call.
        /// </summary>
        [EnumMember(Value = "Captain")]
        Captain,

        /// <summary>
        /// Submitted by the user through a built-in quick action form.
        /// </summary>
        [EnumMember(Value = "QuickAction")]
        QuickAction
    }
}
