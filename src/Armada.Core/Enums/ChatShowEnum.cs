namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How much of a text a channel is shown.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChatShowEnum
    {
        /// <summary>
        /// The first part, and where the whole text is.
        /// </summary>
        Summaries,

        /// <summary>
        /// The whole text, in as many posts as it takes.
        /// </summary>
        Full
    }
}
