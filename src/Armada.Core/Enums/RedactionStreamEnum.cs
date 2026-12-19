namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a delivered secret was removed from text.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RedactionStreamEnum
    {
        /// <summary>
        /// Output, logs and traces of a process.
        /// </summary>
        Log,

        /// <summary>
        /// An event, or a change sent to clients.
        /// </summary>
        Event,

        /// <summary>
        /// What a mission hands on: its output, its changes and its failure.
        /// </summary>
        Handoff,

        /// <summary>
        /// A message, a question, a finding, a note or a memory.
        /// </summary>
        Message,

        /// <summary>
        /// A stored file.
        /// </summary>
        Artifact,

        /// <summary>
        /// Work exchanged with another agent.
        /// </summary>
        A2A,

        /// <summary>
        /// The black box.
        /// </summary>
        BlackBox
    }
}
