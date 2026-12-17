namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// State of an upgrade run.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum UpgradeReportStatusEnum
    {
        /// <summary>
        /// The upgrade has begun and has not finished.
        /// </summary>
        Running,

        /// <summary>
        /// Everything was moved, verified and dropped.
        /// </summary>
        Completed,

        /// <summary>
        /// A verification stopped the upgrade. Nothing was dropped, and the next start continues the same run.
        /// </summary>
        Failed
    }
}
