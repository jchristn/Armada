namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What allows one employee to contact another.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ContactLineEnum
    {
        /// <summary>
        /// Nothing does.
        /// </summary>
        None,

        /// <summary>
        /// The directory reaches it directly: a manager or somebody below, a shared employee, or a team connection.
        /// </summary>
        Directory,

        /// <summary>
        /// Both take part in the thread that is answered.
        /// </summary>
        Thread,

        /// <summary>
        /// Both work in the same open lineage.
        /// </summary>
        Lineage
    }
}
