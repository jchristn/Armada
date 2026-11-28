namespace Armada.Runtimes.Usage
{
    /// <summary>Host-local credential read result. Never persisted, logged or sent over the Harbor link.</summary>
    public class UsageProbeCredential
    {
        /// <summary>Existing bearer token; never refreshed by a quota probe.</summary>
        public string? AccessToken { get; set; }
        /// <summary>Stable provider-issued account identity, kept on this host.</summary>
        public string? AccountIdentity { get; set; }
        /// <summary>Active local profile reference for host-local HMAC namespacing (the login id for a runtime login).</summary>
        public string? Profile { get; set; }
        /// <summary>Access-token expiry of the saved sign-in in Unix milliseconds (0 when unrecorded), or null when unknown.</summary>
        public long? Freshness { get; set; }
        /// <summary>Freshness of the sign-in the usage endpoint rejected with 401, or null when it was not rejected.</summary>
        public long? RejectedFreshness { get; set; }
    }
}
