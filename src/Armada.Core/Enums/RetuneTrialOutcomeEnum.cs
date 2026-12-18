namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a finished trial or shadow run showed, under the number rules: a difference counts only when the two 95% Wilson intervals do not overlap.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RetuneTrialOutcomeEnum
    {
        /// <summary>
        /// The revision did better than the one in use.
        /// </summary>
        Better,

        /// <summary>
        /// The revision did worse than the one in use.
        /// </summary>
        Worse,

        /// <summary>
        /// No measurable change, or too few missions to tell.
        /// </summary>
        Inconclusive,

        /// <summary>
        /// It was stopped before it could tell.
        /// </summary>
        Stopped
    }
}
