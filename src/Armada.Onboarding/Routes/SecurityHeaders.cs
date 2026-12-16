namespace Armada.Onboarding.Routes
{
    using System;
    using WatsonWebserver.Core;

    /// <summary>
    /// Security headers on every response: a content security policy that allows the payment provider's script and
    /// frames, nosniff, a strict referrer policy, no framing, and HSTS when the public URL is HTTPS.
    /// </summary>
    public static class SecurityHeaders
    {
        /// <summary>
        /// The content security policy.
        /// </summary>
        public const string ContentSecurityPolicy =
            "default-src 'self'; " +
            "script-src 'self' https://js.stripe.com; " +
            "frame-src https://js.stripe.com https://hooks.stripe.com; " +
            "connect-src 'self' https://api.stripe.com; " +
            "img-src 'self' data: https:; " +
            "style-src 'self' 'unsafe-inline'; " +
            "font-src 'self' data:; " +
            "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

        /// <summary>
        /// Add the headers.
        /// </summary>
        /// <param name="response">Response.</param>
        /// <param name="https">Whether the public URL is HTTPS.</param>
        /// <exception cref="ArgumentNullException">The response is null.</exception>
        public static void Apply(HttpResponseBase response, bool https)
        {
            ArgumentNullException.ThrowIfNull(response);
            response.Headers["Content-Security-Policy"] = ContentSecurityPolicy;
            response.Headers["X-Content-Type-Options"] = "nosniff";
            response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            response.Headers["X-Frame-Options"] = "DENY";
            if (https) response.Headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
        }
    }
}
