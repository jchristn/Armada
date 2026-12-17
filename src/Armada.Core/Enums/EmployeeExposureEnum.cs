namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who outside its organization may reach an employee.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EmployeeExposureEnum
    {
        /// <summary>
        /// Nobody.
        /// </summary>
        None,

        /// <summary>
        /// Callers of the same tenant.
        /// </summary>
        Tenant,

        /// <summary>
        /// Any caller.
        /// </summary>
        Public
    }
}
