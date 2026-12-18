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
        FreezeOrganization,

        /// <summary>
        /// Let it happen only when a person approves it: the act is refused and filed as a request (a hire request, a retune
        /// proposal) that a person approves, edits or denies.
        /// </summary>
        RequestApproval
    }
}
