namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What decided which employee does a stage.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StageEmployeeSourceEnum
    {
        /// <summary>
        /// No employee does it: the work names none, or a name that matches none.
        /// </summary>
        None,

        /// <summary>
        /// The mission or the voyage assigned the employee.
        /// </summary>
        Assignment,

        /// <summary>
        /// The pipeline stage names the employee.
        /// </summary>
        Stage,

        /// <summary>
        /// The shared built-in employee holds the duty.
        /// </summary>
        BuiltIn
    }
}
