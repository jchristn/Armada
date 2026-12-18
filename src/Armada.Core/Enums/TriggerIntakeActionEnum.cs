namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an intake rule does with what arrives (AG-5.8).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TriggerIntakeActionEnum
    {
        /// <summary>
        /// Create an objective owned by the trigger's executive, or update the one with the same source id, and tell the executive in one digest.
        /// </summary>
        CreateObjective,

        /// <summary>
        /// File a message in the employee's inbox, for its next run. Nothing starts a turn for it.
        /// </summary>
        FileMessage,

        /// <summary>
        /// Wake the employee with a digest of what arrived.
        /// </summary>
        WakeEmployee
    }
}
