namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Which messages of a channel count.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChatListenEnum
    {
        /// <summary>
        /// Only messages that mention the app. Direct messages always count.
        /// </summary>
        Mentions,

        /// <summary>
        /// Every message of the channel.
        /// </summary>
        Everything
    }
}
