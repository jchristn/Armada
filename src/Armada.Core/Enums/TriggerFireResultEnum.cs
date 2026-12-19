namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an accepted fire started (AG-5.7).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TriggerFireResultEnum
    {
        /// <summary>
        /// Held in a batch with the fires that follow it within the batch window; one digest starts for all of them.
        /// </summary>
        Waiting,

        /// <summary>
        /// Started what the trigger aims at. StartedKind and StartedId name it.
        /// </summary>
        Started,

        /// <summary>
        /// Not started: a freeze or a guard holds the work, or the target is gone or paused.
        /// </summary>
        Skipped,

        /// <summary>
        /// Not started: the start failed. ResultMessage says why.
        /// </summary>
        Failed,

        /// <summary>
        /// A test without firing: nothing started.
        /// </summary>
        Previewed
    }
}
