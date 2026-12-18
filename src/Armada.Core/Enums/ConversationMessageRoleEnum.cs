namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Author role of a conversation message.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ConversationMessageRoleEnum
    {
        /// <summary>
        /// Written by the conversation's owner.
        /// </summary>
        [EnumMember(Value = "User")]
        User,

        /// <summary>
        /// Written by the conversation's captain.
        /// </summary>
        [EnumMember(Value = "Assistant")]
        Assistant,

        /// <summary>
        /// Written by Armada itself (action results, work updates, errors).
        /// </summary>
        [EnumMember(Value = "System")]
        System
    }
}
