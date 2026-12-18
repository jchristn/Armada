namespace Armada.Server.Routes
{
    using System;

    /// <summary>
    /// The Kind a caller put in the body of POST /api/v1/credentials, which creates personal tokens only. A different kind is
    /// refused with the route that creates it, so that a script does not get a personal token it did not ask for.
    /// </summary>
    internal sealed class CredentialKindProbe
    {
        /// <summary>
        /// The kind named in the body, or null.
        /// </summary>
        public string? Kind { get; set; } = null;

        /// <summary>
        /// Why the body is refused, or null when it names no kind or the personal one.
        /// </summary>
        /// <returns>The message, or null.</returns>
        internal string? Refusal()
        {
            if (String.IsNullOrWhiteSpace(Kind) || String.Equals(Kind, "Personal", StringComparison.OrdinalIgnoreCase)) return null;
            string route = Kind.Trim().ToLowerInvariant() switch
            {
                "harness" => "POST /api/v1/credentials/harness",
                "harbor" => "POST /api/v1/credentials/harbor",
                "provisioning" => "POST /api/v1/credentials/provisioning",
                "session" => "POST /api/v1/authenticate",
                _ => ""
            };
            return route.Length == 0
                ? "Kind " + Kind + " is not a kind of token. This route creates personal tokens; leave Kind out."
                : "This route creates personal tokens. A " + Kind + " credential is created with " + route + ".";
        }
    }
}
