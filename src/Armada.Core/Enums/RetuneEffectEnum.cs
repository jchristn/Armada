namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a retune does when it is carried out.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RetuneEffectEnum
    {
        /// <summary>
        /// The new definition becomes the active revision.
        /// </summary>
        Activates,

        /// <summary>
        /// The new definition is stored as a draft revision and takes a share of the employee's real missions.
        /// </summary>
        StartsTrial,

        /// <summary>
        /// The new definition is stored as a draft revision and past missions are replayed against it, read-only.
        /// </summary>
        StartsShadowRun,

        /// <summary>
        /// The change is aimed at one vessel or fleet and is written as a project profile override. The definition stays.
        /// </summary>
        WritesProjectOverride,

        /// <summary>
        /// The caller may not make the change by itself, so it becomes a request in Needs You.
        /// </summary>
        BecomesRequest,

        /// <summary>
        /// The change is refused. The refusals say why.
        /// </summary>
        Refused
    }
}
