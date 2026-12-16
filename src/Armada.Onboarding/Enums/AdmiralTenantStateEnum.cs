namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Tenant state as the Admiral knows it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AdmiralTenantStateEnum
    {
        /// <summary>
        /// Sign-in and tokens work.
        /// </summary>
        Active,

        /// <summary>
        /// Sign-in and tokens are refused.
        /// </summary>
        Suspended,

        /// <summary>
        /// Sign-in and tokens are refused; the tenant is purged after DeletionScheduledUtc.
        /// </summary>
        PendingDeletion
    }
}
