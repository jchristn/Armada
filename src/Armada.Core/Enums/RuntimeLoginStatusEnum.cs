namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Last observed state of a runtime login.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginStatusEnum
    {
        /// <summary>Not verified since it was created or changed.</summary>
        Unverified,
        /// <summary>The harness reports a usable sign-in or a key is present.</summary>
        SignedIn,
        /// <summary>The harness reports no sign-in; the operator must sign in again.</summary>
        SignedOut,
        /// <summary>The sign-in exists but has expired and could not be renewed.</summary>
        Expired,
        /// <summary>The login's host (the Admiral host or a Harbor) could not be reached.</summary>
        Unreachable,
        /// <summary>Verification failed for another reason; see the status detail.</summary>
        Error
    }
}
