namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a consult stands.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ConsultStateEnum
    {
        /// <summary>
        /// The answerer's turn waits for a captain.
        /// </summary>
        Queued,

        /// <summary>
        /// The answerer is reading and writing its answer.
        /// </summary>
        Running,

        /// <summary>
        /// The answer is on the consult.
        /// </summary>
        Answered,

        /// <summary>
        /// The consult time ran out first. The question may be asked again.
        /// </summary>
        Unanswered,

        /// <summary>
        /// The answerer's turn failed, or the Admiral restarted while it ran.
        /// </summary>
        Failed,

        /// <summary>
        /// The turn was stopped before it answered.
        /// </summary>
        Cancelled
    }
}
