namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether a lineage may start work.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum LineageStateEnum
    {
        /// <summary>
        /// Its work may start.
        /// </summary>
        Open,

        /// <summary>
        /// A freeze holds it, so nothing in it starts.
        /// </summary>
        Frozen,

        /// <summary>
        /// Its work has finished, or a person closed it.
        /// </summary>
        Closed
    }
}
