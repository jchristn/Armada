namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What became of one step of a manifest apply.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ManifestStepOutcomeEnum
    {
        /// <summary>
        /// A preview: the step would run.
        /// </summary>
        Planned,

        /// <summary>
        /// The step ran.
        /// </summary>
        Applied,

        /// <summary>
        /// The caller may not do it, so it waits for a person in Needs You.
        /// </summary>
        Requested,

        /// <summary>
        /// The step was not allowed and nothing was written for it. The message says why.
        /// </summary>
        Refused,

        /// <summary>
        /// The step could not be written. The message says why.
        /// </summary>
        Failed,

        /// <summary>
        /// A revert undid the step.
        /// </summary>
        Reverted,

        /// <summary>
        /// A revert left the step as it was. The message says why.
        /// </summary>
        NotReverted
    }
}
