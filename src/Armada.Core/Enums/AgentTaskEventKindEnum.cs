namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a step in a task's history holds.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AgentTaskEventKindEnum
    {
        /// <summary>
        /// A change of state.
        /// </summary>
        State,

        /// <summary>
        /// A message from the caller or the employee, as A2A carries it.
        /// </summary>
        Message,

        /// <summary>
        /// An artifact the employee produced, as A2A carries it.
        /// </summary>
        Artifact
    }
}
