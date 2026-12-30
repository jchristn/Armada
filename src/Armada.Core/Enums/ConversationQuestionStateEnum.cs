namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a set of questions in a conversation stands. Every state but Open is final.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ConversationQuestionStateEnum
    {
        /// <summary>
        /// It waits for a person.
        /// </summary>
        [EnumMember(Value = "Open")]
        Open,

        /// <summary>
        /// A person answered it.
        /// </summary>
        [EnumMember(Value = "Answered")]
        Answered,

        /// <summary>
        /// A person closed it without an answer.
        /// </summary>
        [EnumMember(Value = "Dismissed")]
        Dismissed,

        /// <summary>
        /// A person wrote an ordinary message instead.
        /// </summary>
        [EnumMember(Value = "Superseded")]
        Superseded
    }
}
