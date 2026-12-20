namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a release approval stands (AG-8.11).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReleaseApprovalStateEnum
    {
        /// <summary>
        /// It waits for a person.
        /// </summary>
        Open,

        /// <summary>
        /// A person approved it.
        /// </summary>
        Approved,

        /// <summary>
        /// A person denied it (the stored value stays Rejected).
        /// </summary>
        Rejected,

        /// <summary>
        /// What it was based on moved before it was answered.
        /// </summary>
        Stale,

        /// <summary>
        /// Its release was cancelled.
        /// </summary>
        Closed
    }
}
