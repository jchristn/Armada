namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A chat service Armada connects to (AG-16.2).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChatProviderEnum
    {
        /// <summary>
        /// Slack.
        /// </summary>
        Slack,

        /// <summary>
        /// Microsoft Teams.
        /// </summary>
        Teams
    }
}
