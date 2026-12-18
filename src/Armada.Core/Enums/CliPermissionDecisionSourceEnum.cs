namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What decided a CLI permission request.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CliPermissionDecisionSourceEnum
    {
        /// <summary>
        /// A person decided it in Armada (dashboard, TUI, REST, WebSocket, or MCP).
        /// </summary>
        [EnumMember(Value = "Approver")]
        Approver,

        /// <summary>
        /// A remembered allow rule matched.
        /// </summary>
        [EnumMember(Value = "AllowRule")]
        AllowRule,

        /// <summary>
        /// A deny rule matched.
        /// </summary>
        [EnumMember(Value = "DenyRule")]
        DenyRule,

        /// <summary>
        /// The request's conversation was set to Bypass (Allow for this conversation), so the call was allowed
        /// without asking.
        /// </summary>
        [EnumMember(Value = "ConversationBypass")]
        ConversationBypass,

        /// <summary>
        /// Nobody decided in time and the run was dispatched with Approve as its answer for that case. Also on older rows
        /// that were denied for it.
        /// </summary>
        [EnumMember(Value = "Timeout")]
        Timeout,

        /// <summary>
        /// The session ended before a decision.
        /// </summary>
        [EnumMember(Value = "Cancelled")]
        Cancelled,

        /// <summary>
        /// Armada could not show the request to anyone who could decide it (storing the request or posting its Ask card
        /// failed, after one retry of a transient failure), so it was denied at once instead of waiting unseen until the
        /// timeout. The decision message names the reason.
        /// </summary>
        [EnumMember(Value = "DeliveryFailed")]
        DeliveryFailed
    }
}
