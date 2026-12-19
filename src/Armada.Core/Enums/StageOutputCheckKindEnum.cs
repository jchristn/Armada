namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A check of a stage's result that needs no repository (AG-6.13, docs/DUTIES.md). A failed check gets one repair
    /// attempt and then fails the stage, as an output contract does.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StageOutputCheckKindEnum
    {
        /// <summary>
        /// The submitted result matches the employee's result schema.
        /// </summary>
        SchemaValid,

        /// <summary>
        /// Every artifact the result names exists.
        /// </summary>
        ArtifactPresent,

        /// <summary>
        /// Every link in the result's sources answers.
        /// </summary>
        LinksResolve,

        /// <summary>
        /// The result's text is no longer than the limit, in characters.
        /// </summary>
        LengthWithin
    }
}
