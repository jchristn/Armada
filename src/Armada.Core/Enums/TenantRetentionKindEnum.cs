namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Records that a tenant's plan keeps for a number of days of its own.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TenantRetentionKindEnum
    {
        /// <summary>
        /// Settled findings.
        /// </summary>
        Findings,

        /// <summary>
        /// Messages between employees.
        /// </summary>
        Messages,

        /// <summary>
        /// Insights rollups and lineage summaries, which the plan's general retention binds.
        /// </summary>
        Rollups
    }
}
