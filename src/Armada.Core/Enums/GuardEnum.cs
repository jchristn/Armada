namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The guards. The name is what a refusal carries in its guard field.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum GuardEnum
    {
        /// <summary>
        /// Turns and missions under one root.
        /// </summary>
        LineageWork,

        /// <summary>
        /// Days a lineage stays open.
        /// </summary>
        LineageAge,

        /// <summary>
        /// Lineages that an organization opens by itself in a day.
        /// </summary>
        RootsOpened,

        /// <summary>
        /// Turns and missions of an organization in a day.
        /// </summary>
        RunsPerDay,

        /// <summary>
        /// Assignments nested inside assignments.
        /// </summary>
        DelegationDepth
    }
}
