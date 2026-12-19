namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How an item in an employee's inbox was disposed of.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InboxItemOutcomeEnum
    {
        /// <summary>
        /// A run that held it finished.
        /// </summary>
        Answered,

        /// <summary>
        /// The run that held it failed, and the failure was shown.
        /// </summary>
        Failed,

        /// <summary>
        /// A person or a freeze stopped the run that held it.
        /// </summary>
        Cancelled,

        /// <summary>
        /// The Admiral stopped while a run held it, and the conversation says so.
        /// </summary>
        Interrupted,

        /// <summary>
        /// Nothing had to be done about it any more.
        /// </summary>
        Skipped,

        /// <summary>
        /// The run marked it done with ack_incoming_item.
        /// </summary>
        Acknowledged,

        /// <summary>
        /// It was delivered three times without a disposition and went to the employee's manager.
        /// </summary>
        Forwarded,

        /// <summary>
        /// It went stale before a run disposed of it.
        /// </summary>
        Expired
    }
}
