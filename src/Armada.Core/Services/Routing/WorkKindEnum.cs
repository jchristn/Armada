namespace Armada.Core.Services.Routing
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the text of a mission asks for, as far as the dispatch check can tell.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    internal enum WorkKindEnum
    {
        /// <summary>Work of one duty, which may be rerouted.</summary>
        Clear,

        /// <summary>Work of one duty that is only warned about.</summary>
        WarnOnly,

        /// <summary>A code change and an operation in one mission.</summary>
        Mixed,

        /// <summary>Software work: the default.</summary>
        Build,

        /// <summary>A step that belongs to any work, such as checking or reporting.</summary>
        Neutral
    }
}
