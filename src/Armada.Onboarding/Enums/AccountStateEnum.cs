namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// State of an onboarding account.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AccountStateEnum
    {
        /// <summary>
        /// The tenant is usable.
        /// </summary>
        Active,

        /// <summary>
        /// The tenant is suspended (for example after non-payment).
        /// </summary>
        Suspended,

        /// <summary>
        /// Deletion was requested; the tenant is purged after the grace period.
        /// </summary>
        PendingDeletion,

        /// <summary>
        /// The tenant was purged.
        /// </summary>
        Deleted
    }
}
