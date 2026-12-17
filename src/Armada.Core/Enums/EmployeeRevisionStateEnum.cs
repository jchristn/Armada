namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where one revision of an employee's definition stands. At most one revision of an employee is Active.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EmployeeRevisionStateEnum
    {
        /// <summary>
        /// Written and not in use.
        /// </summary>
        Draft,

        /// <summary>
        /// Used for a share of the employee's missions.
        /// </summary>
        Trial,

        /// <summary>
        /// The definition in use.
        /// </summary>
        Active,

        /// <summary>
        /// Replaced by a later change.
        /// </summary>
        Superseded,

        /// <summary>
        /// Replaced by a rollback to an earlier definition.
        /// </summary>
        RolledBack
    }
}
