namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What one fire or one batch of fires started.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TriggerStartKindEnum
    {
        /// <summary>
        /// A wake of an employee or a standing order.
        /// </summary>
        Wake,

        /// <summary>
        /// A message in an employee's inbox.
        /// </summary>
        Message,

        /// <summary>
        /// An objective, created or updated.
        /// </summary>
        Objective,

        /// <summary>
        /// A voyage dispatched on a pipeline.
        /// </summary>
        Voyage
    }
}
