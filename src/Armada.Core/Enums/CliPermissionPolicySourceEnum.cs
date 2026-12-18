namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where an effective CLI permission policy came from (most specific first).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CliPermissionPolicySourceEnum
    {
        /// <summary>
        /// The conversation's own override.
        /// </summary>
        [EnumMember(Value = "Conversation")]
        Conversation,

        /// <summary>
        /// The employee's CliPermissionPolicy.
        /// </summary>
        [EnumMember(Value = "Employee")]
        Employee,

        /// <summary>
        /// The captain's CliPermissionPolicy.
        /// </summary>
        [EnumMember(Value = "Captain")]
        Captain,

        /// <summary>
        /// A Deny rule for every tool that applies to the run. It turns Bypass into Refuse.
        /// </summary>
        [EnumMember(Value = "DenyRule")]
        DenyRule,

        /// <summary>
        /// The server default (Permissions.TurnDefaultPolicy or Permissions.MissionDefaultPolicy).
        /// </summary>
        [EnumMember(Value = "ServerDefault")]
        ServerDefault,

        /// <summary>Explicit per-dispatch unattended approval choice.</summary>
        RunApproval
    }
}
