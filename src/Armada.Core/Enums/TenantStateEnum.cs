namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Lifecycle state of a tenant on a hosted Admiral (1.8.0). Only an Active tenant can sign in or use its tokens.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TenantStateEnum
    {
        /// <summary>
        /// The tenant works normally.
        /// </summary>
        [EnumMember(Value = "Active")]
        Active,

        /// <summary>
        /// Sign-in, tokens, dispatch and Harbor links are refused; the data is kept.
        /// </summary>
        [EnumMember(Value = "Suspended")]
        Suspended,

        /// <summary>
        /// As Suspended, and the tenant is purged once its deletion date passes.
        /// </summary>
        [EnumMember(Value = "PendingDeletion")]
        PendingDeletion
    }
}
