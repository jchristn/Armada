namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How an employee reaches another one it found in the directory (AG-3.9).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DirectoryReachEnum
    {
        /// <summary>
        /// It is the caller.
        /// </summary>
        Self,

        /// <summary>
        /// A line exists: a manager above, an employee below, a team connection, or a shared employee.
        /// </summary>
        Direct,

        /// <summary>
        /// No line exists: ask the common manager, which the entry names.
        /// </summary>
        ThroughManager,

        /// <summary>
        /// Another organization with no line to it. Only a person who looks from an employee sees such an entry.
        /// </summary>
        Unreachable
    }
}
