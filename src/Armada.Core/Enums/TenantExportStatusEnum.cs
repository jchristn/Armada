namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Progress of a tenant data export (1.8.0).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TenantExportStatusEnum
    {
        /// <summary>Queued.</summary>
        [EnumMember(Value = "Pending")]
        Pending,

        /// <summary>Being written.</summary>
        [EnumMember(Value = "Running")]
        Running,

        /// <summary>Ready to download until it expires.</summary>
        [EnumMember(Value = "Completed")]
        Completed,

        /// <summary>Failed; see Error.</summary>
        [EnumMember(Value = "Failed")]
        Failed,

        /// <summary>Past its expiry; the archive was deleted.</summary>
        [EnumMember(Value = "Expired")]
        Expired
    }
}
