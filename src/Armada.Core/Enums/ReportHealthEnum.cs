namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How healthy the work a report covers is.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReportHealthEnum
    {
        /// <summary>
        /// Nothing needs attention.
        /// </summary>
        Healthy,

        /// <summary>
        /// Something may go wrong without attention.
        /// </summary>
        AtRisk,

        /// <summary>
        /// Something is wrong now.
        /// </summary>
        Unhealthy,

        /// <summary>
        /// Not known: no report, or nothing measured.
        /// </summary>
        Unknown
    }
}
