namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a one-time token is for.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum OneTimeTokenPurposeEnum
    {
        /// <summary>
        /// Sets a new password.
        /// </summary>
        PasswordReset,

        /// <summary>
        /// Confirms a new email address.
        /// </summary>
        EmailChange
    }
}
