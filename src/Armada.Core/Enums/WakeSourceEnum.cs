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
        /// A one-time wake: the employee asked to be woken once, or a person asked it for the employee.
        /// </summary>
        Once,

        /// <summary>
        /// Messages in a chat channel: those the employee listens to, without a standing order, or those a trigger of the kind
        /// Chat took.
        /// </summary>
        Chat
    }
}
