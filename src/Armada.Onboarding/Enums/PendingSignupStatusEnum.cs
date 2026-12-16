namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Status of a pending sign-up.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PendingSignupStatusEnum
    {
        /// <summary>
        /// Waiting for email verification, or verified and waiting for a provisioning retry.
        /// </summary>
        Pending,

        /// <summary>
        /// A worker holds the sign-up and is provisioning it.
        /// </summary>
        Provisioning,

        /// <summary>
        /// The tenant and account exist.
        /// </summary>
        Provisioned,

        /// <summary>
        /// The sign-up cannot complete (for example its code was used up).
        /// </summary>
        Failed,

        /// <summary>
        /// A newer sign-up for the same email replaced it.
        /// </summary>
        Superseded
    }
}
