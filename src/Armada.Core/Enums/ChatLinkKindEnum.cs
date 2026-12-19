namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a channel is tied to (AG-16.3).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChatLinkKindEnum
    {
        /// <summary>
        /// The office of an executive: people talk to it.
        /// </summary>
        Office,

        /// <summary>
        /// What the employees of a team say to each other.
        /// </summary>
        TeamFeed,

        /// <summary>
        /// One piece of work, from its request to everything it caused.
        /// </summary>
        Lineage,

        /// <summary>
        /// The decisions that wait for a person.
        /// </summary>
        NeedsYou
    }
}
