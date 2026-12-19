namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether the condition of an organization alert holds.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum OrgAlertStatusEnum
    {
        /// <summary>
        /// The condition holds.
        /// </summary>
        Open,

        /// <summary>
        /// The condition ended. The alert opens again when it comes back.
        /// </summary>
        Resolved
    }
}
