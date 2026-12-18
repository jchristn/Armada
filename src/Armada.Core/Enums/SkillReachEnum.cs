namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Which employees a skill reaches by itself (AG-3.8). Any skill also reaches an employee it is attached to, and a vessel's project profile names skills for every mission on it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SkillReachEnum
    {
        /// <summary>
        /// No employee by itself: it reaches those it is attached to and the missions of a project profile that names it.
        /// </summary>
        Tenant,

        /// <summary>
        /// An employee and everyone below it.
        /// </summary>
        Subtree,

        /// <summary>
        /// One employee.
        /// </summary>
        Employee
    }
}
