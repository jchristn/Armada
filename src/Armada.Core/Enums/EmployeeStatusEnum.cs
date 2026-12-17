namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether an employee takes work.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EmployeeStatusEnum
    {
        /// <summary>
        /// Takes work.
        /// </summary>
        Active,

        /// <summary>
        /// Starts no new work until a freeze is released.
        /// </summary>
        Frozen,

        /// <summary>
        /// Takes no work any more. The record and its history are kept.
        /// </summary>
        Retired
    }
}
