namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What made a wake due.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WakeSourceEnum
    {
        /// <summary>
        /// The order's schedule.
        /// </summary>
        Schedule,

        /// <summary>
        /// A person or the order's owner woke it now. The schedule does not move.
        /// </summary>
        Manual,

        /// <summary>
        /// A webhook trigger fired.
        /// </summary>
        Webhook,

        /// <summary>
        /// An Armada event trigger fired.
        /// </summary>
        Event,

        /// <summary>
        /// A GitHub trigger fired.
        /// </summary>
        GitHub,

        /// <summary>
        /// An item arrived in the employee's inbox.
        /// </summary>
        Message,

        /// <summary>
        /// An escalation the employee raised was answered.
        /// </summary>
        EscalationAnswer,

        /// <summary>
        /// Work the employee started finished.
        /// </summary>
        FinishedWork,

        /// <summary>
        /// A task arrived over A2A.
        /// </summary>
        Task
    }
}
