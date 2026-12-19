namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a post to a chat is.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChatPostStateEnum
    {
        /// <summary>
        /// It waits for its turn, for the limit of the provider, or for a freeze to end.
        /// </summary>
        Waiting,

        /// <summary>
        /// It is being sent.
        /// </summary>
        Sending,

        /// <summary>
        /// The provider took it.
        /// </summary>
        Sent,

        /// <summary>
        /// It was given up. Error says why.
        /// </summary>
        Undelivered
    }
}
