namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What happened when the login's host tried to renew an idle subscription sign-in.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginRenewalOutcomeEnum
    {
        /// <summary>The saved sign-in is still fresh, possibly because another process renewed it first.</summary>
        NotNeeded,
        /// <summary>A new access token (and possibly a rotated refresh token) was saved.</summary>
        Renewed,
        /// <summary>A mission or another exclusive operation holds the login, so the harness owns its tokens.</summary>
        InUse,
        /// <summary>The provider rejected the refresh token, or the saved login has none. The operator must sign in again.</summary>
        Rejected,
        /// <summary>The renewal could not complete (network, timeout, unreadable Keychain, malformed answer). Nothing changed.</summary>
        Failed
    }
}
