namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Status of an Admiral tenant export.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TenantExportStatusEnum
    {
        /// <summary>
        /// Queued.
        /// </summary>
        Pending,

        /// <summary>
        /// Being written.
        /// </summary>
        Running,

        /// <summary>
        /// Ready to download.
        /// </summary>
        Completed,

        /// <summary>
        /// Failed.
        /// </summary>
        Failed,

        /// <summary>
        /// No longer available.
        /// </summary>
        Expired
    }
}
