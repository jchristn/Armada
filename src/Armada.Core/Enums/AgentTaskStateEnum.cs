namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a task stands. The names are A2A's task states, so that an A2A request and an assignment share one record.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AgentTaskStateEnum
    {
        /// <summary>
        /// Filed and not yet taken up: the employee's turn or the work it stands for has not started.
        /// </summary>
        Submitted,

        /// <summary>
        /// The employee is working on it: its turn runs, or the work it stands for runs.
        /// </summary>
        Working,

        /// <summary>
        /// Waits for an answer from whoever asked.
        /// </summary>
        InputRequired,

        /// <summary>
        /// Waits for an approval that only the employee's own people can give.
        /// </summary>
        AuthRequired,

        /// <summary>
        /// Finished, with its result.
        /// </summary>
        Completed,

        /// <summary>
        /// Ended without a result.
        /// </summary>
        Failed,

        /// <summary>
        /// Cancelled before it finished.
        /// </summary>
        Canceled,

        /// <summary>
        /// Refused by authority, a guard, a quota or a freeze.
        /// </summary>
        Rejected
    }
}
