namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What started a lineage.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum LineageRootKindEnum
    {
        /// <summary>
        /// A person asked for it directly.
        /// </summary>
        Person,

        /// <summary>
        /// It serves an objective.
        /// </summary>
        Objective,

        /// <summary>
        /// A schedule woke an employee.
        /// </summary>
        Schedule,

        /// <summary>
        /// A trigger fired.
        /// </summary>
        Trigger,

        /// <summary>
        /// An employee of another Admiral asked for it.
        /// </summary>
        Peer,

        /// <summary>
        /// A release opened update work in a repository that depends on it (AG-8.16). It always has a cause and is never a root.
        /// </summary>
        Release
    }
}
