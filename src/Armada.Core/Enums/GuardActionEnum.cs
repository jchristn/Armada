namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a guard does when it trips.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum GuardActionEnum
    {
        /// <summary>
        /// Refuses the act until the day ends.
        /// </summary>
        Refuse,

        /// <summary>
        /// Freezes everything under the root and asks a person.
        /// </summary>
        FreezeLineage,

        /// <summary>
        /// Freezes the organization and asks a person.
        /// </summary>
        FreezeOrganization
    }
}
