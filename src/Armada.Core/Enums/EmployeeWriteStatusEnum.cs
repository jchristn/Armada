namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Outcome of a write to an employee.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EmployeeWriteStatusEnum
    {
        /// <summary>
        /// The write was made, or nothing had to change.
        /// </summary>
        Ok,

        /// <summary>
        /// No such employee or revision is visible to the caller.
        /// </summary>
        NotFound,

        /// <summary>
        /// The caller may see the employee and not change it.
        /// </summary>
        Forbidden,

        /// <summary>
        /// The request is not valid.
        /// </summary>
        Invalid,

        /// <summary>
        /// The change would break the organization tree. The result's TreeRefusal says how.
        /// </summary>
        TreeRefused,

        /// <summary>
        /// Other writers kept changing the employee. Read it again and retry.
        /// </summary>
        Conflict
    }
}
