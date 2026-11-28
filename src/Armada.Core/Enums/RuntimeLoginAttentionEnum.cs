namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a runtime login needs an operator, in the order the summary route lists them (most urgent first).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginAttentionEnum
    {
        /// <summary>The harness is not signed in; captains on the login wait.</summary>
        SignedOut,
        /// <summary>The sign-in expired; captains on the login wait.</summary>
        Expired,
        /// <summary>The login's host did not answer.</summary>
        Unreachable,
        /// <summary>The last check failed.</summary>
        Error,
        /// <summary>Automatic renewal failed at least twice in a row.</summary>
        RenewalFailing,
        /// <summary>The sign-in expires within <c>RuntimeLogins.ExpiryWarningDays</c>.</summary>
        Expiring
    }
}
