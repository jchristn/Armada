namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Which line lets an employee contact another one directly (AG-3.9, AG-3.11).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DirectoryLineEnum
    {
        /// <summary>
        /// The other is one of its managers.
        /// </summary>
        Manager,

        /// <summary>
        /// The other is below it.
        /// </summary>
        Report,

        /// <summary>
        /// A team connection joins the two subtrees.
        /// </summary>
        TeamConnection,

        /// <summary>
        /// The other is a shared employee, which any organization may give work.
        /// </summary>
        Shared
    }
}
