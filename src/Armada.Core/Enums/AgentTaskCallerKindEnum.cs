namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who asked for a task.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AgentTaskCallerKindEnum
    {
        /// <summary>
        /// Another employee, its manager when the task is an assignment.
        /// </summary>
        Employee,

        /// <summary>
        /// A person.
        /// </summary>
        Person,

        /// <summary>
        /// An agent outside the Admiral, over A2A.
        /// </summary>
        Peer
    }
}
