namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where an item in an employee's inbox is.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InboxItemStateEnum
    {
        /// <summary>
        /// Waits until it is handed to a run.
        /// </summary>
        Pending,

        /// <summary>
        /// A run holds it.
        /// </summary>
        Delivered,

        /// <summary>
        /// Disposed. It never moves again.
        /// </summary>
        Done
    }
}
