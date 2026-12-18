namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who placed a freeze.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FreezePlacerEnum
    {
        /// <summary>
        /// A person.
        /// </summary>
        Person,

        /// <summary>
        /// An employee, within its own subtree.
        /// </summary>
        Manager,

        /// <summary>
        /// A guard. Only a person releases it.
        /// </summary>
        Guard
    }
}
