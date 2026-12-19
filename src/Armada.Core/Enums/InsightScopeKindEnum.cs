namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a caller sees in Insights.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InsightScopeKindEnum
    {
        /// <summary>Everything of its tenant.</summary>
        Tenant = 0,
        /// <summary>The organizations whose executive the person may talk to.</summary>
        Offices = 1,
        /// <summary>An employee and everyone below it.</summary>
        Subtree = 2
    }
}
