namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a harness session belongs to (AG-5.13).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RunSessionOwnerEnum
    {
        /// <summary>
        /// A conversation: its turns continue one session.
        /// </summary>
        Conversation,

        /// <summary>
        /// A standing order: its wakes continue one session, apart from the session of the thread they run in.
        /// </summary>
        StandingOrder
    }
}
