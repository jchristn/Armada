namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a revision of an employee's definition came about. The server derives it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EmployeeRevisionOriginEnum
    {
        /// <summary>
        /// A person made the change.
        /// </summary>
        Person,

        /// <summary>
        /// An agent made the change that a person confirmed.
        /// </summary>
        PersonDirected,

        /// <summary>
        /// An agent made the change by itself.
        /// </summary>
        SelfInitiated,

        /// <summary>
        /// An organization manifest was applied.
        /// </summary>
        Manifest,

        /// <summary>
        /// An upgrade or the seeding of built-in employees wrote it.
        /// </summary>
        Upgrade
    }
}
