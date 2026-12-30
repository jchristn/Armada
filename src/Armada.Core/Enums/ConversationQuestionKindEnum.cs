namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a person answers a question an employee asks in a conversation. Every kind also takes free text.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ConversationQuestionKindEnum
    {
        /// <summary>
        /// Exactly one of the options.
        /// </summary>
        [EnumMember(Value = "SingleChoice")]
        SingleChoice,

        /// <summary>
        /// One or more of the options.
        /// </summary>
        [EnumMember(Value = "MultiChoice")]
        MultiChoice,

        /// <summary>
        /// Yes (option 1) or no (option 2). The question carries no options of its own.
        /// </summary>
        [EnumMember(Value = "YesNo")]
        YesNo,

        /// <summary>
        /// Text only.
        /// </summary>
        [EnumMember(Value = "OpenText")]
        OpenText
    }
}
