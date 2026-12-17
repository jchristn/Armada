namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a change to the organization tree was refused.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum OrganizationTreeRefusalEnum
    {
        /// <summary>
        /// The manager is not an employee of the same tenant.
        /// </summary>
        ManagerNotFound,

        /// <summary>
        /// The manager is retired.
        /// </summary>
        ManagerRetired,

        /// <summary>
        /// The employee would end up below itself.
        /// </summary>
        Cycle,

        /// <summary>
        /// The employee, or someone below it, would pass the depth limit.
        /// </summary>
        TooDeep,

        /// <summary>
        /// A retiring root executive still has direct reports and no successor was named.
        /// </summary>
        SuccessorRequired,

        /// <summary>
        /// The manager would have more direct reports than one manager may have.
        /// </summary>
        TooManyReports
    }
}
