namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where an employee's work is done.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EmployeeRuntimeKindEnum
    {
        /// <summary>
        /// On this Admiral's captains.
        /// </summary>
        Local,

        /// <summary>
        /// By an agent outside this Admiral.
        /// </summary>
        Remote
    }
}
