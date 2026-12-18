namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What happened to an employee, as reported by the employee.changed event.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EmployeeChangeKindEnum
    {
        /// <summary>
        /// The employee was created.
        /// </summary>
        Created,

        /// <summary>
        /// A field, the definition or the place in the tree changed.
        /// </summary>
        Updated,

        /// <summary>
        /// An earlier revision became the active one again.
        /// </summary>
        RolledBack,

        /// <summary>
        /// The employee was retired, and its direct reports moved.
        /// </summary>
        Retired,

        /// <summary>
        /// A retired employee was brought back.
        /// </summary>
        Restored,

        /// <summary>
        /// The employee moved under another manager.
        /// </summary>
        Moved
    }
}
