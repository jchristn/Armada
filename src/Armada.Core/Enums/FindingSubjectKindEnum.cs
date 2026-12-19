namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a finding is about.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FindingSubjectKindEnum
    {
        /// <summary>
        /// A change to the code: the work of a mission.
        /// </summary>
        Change,

        /// <summary>
        /// A slice of a plan. It is addressed to the planner.
        /// </summary>
        Plan,

        /// <summary>
        /// The requirements. It is addressed to whoever wrote them.
        /// </summary>
        Specification,

        /// <summary>
        /// The instructions an employee was given. It is addressed to the manager that last revised the employee.
        /// </summary>
        Instructions,

        /// <summary>
        /// A report a mission wrote.
        /// </summary>
        Report,

        /// <summary>
        /// A release.
        /// </summary>
        Release
    }
}
