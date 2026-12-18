namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a task asks for.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AgentTaskKindEnum
    {
        /// <summary>
        /// Take on an objective and see it through. The employee works on it in its own turns.
        /// </summary>
        Objective,

        /// <summary>
        /// A voyage on a pipeline, dispatched when the work is assigned.
        /// </summary>
        Voyage,

        /// <summary>
        /// A single mission, dispatched when the work is assigned.
        /// </summary>
        Mission,

        /// <summary>
        /// A question, answered by the employee's next turn.
        /// </summary>
        Question,

        /// <summary>
        /// A consult (AG-7.4): a question to any employee a line reaches, answered in a read-only turn. consult_employee makes it.
        /// </summary>
        Consult
    }
}
