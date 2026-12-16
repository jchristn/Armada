namespace Armada.Onboarding.Services
{
    using System;

    /// <summary>
    /// A request cannot be completed; carries the HTTP status, the error name and a message for the person.
    /// </summary>
    public class OnboardingException : Exception
    {
        /// <summary>
        /// HTTP status.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// Error name (BadRequest, NotAuthorized, Forbidden, NotFound, Conflict, PaymentRequired, SlowDown, Gone,
        /// BadGateway, InternalError).
        /// </summary>
        public string Error { get; }

        /// <summary>
        /// Seconds to wait before retrying (429), or null.
        /// </summary>
        public int? RetryAfterSeconds { get; set; } = null;

        /// <summary>
        /// Body to return instead of the standard error body, or null.
        /// </summary>
        public object? Body { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="statusCode">HTTP status.</param>
        /// <param name="error">Error name.</param>
        /// <param name="message">Message.</param>
        /// <param name="inner">Inner exception.</param>
        public OnboardingException(int statusCode, string error, string message, Exception? inner = null) : base(message, inner)
        {
            StatusCode = statusCode;
            Error = error ?? "BadRequest";
        }

        /// <summary>400.</summary>
        /// <param name="message">Message.</param>
        /// <returns>Exception.</returns>
        public static OnboardingException BadRequest(string message) { return new OnboardingException(400, "BadRequest", message); }

        /// <summary>401.</summary>
        /// <param name="message">Message.</param>
        /// <returns>Exception.</returns>
        public static OnboardingException NotAuthorized(string message = "Sign in first.") { return new OnboardingException(401, "NotAuthorized", message); }

        /// <summary>403.</summary>
        /// <param name="message">Message.</param>
        /// <returns>Exception.</returns>
        public static OnboardingException Forbidden(string message = "You do not have permission to do this.") { return new OnboardingException(403, "Forbidden", message); }

        /// <summary>404.</summary>
        /// <param name="message">Message.</param>
        /// <returns>Exception.</returns>
        public static OnboardingException NotFound(string message = "Not found.") { return new OnboardingException(404, "NotFound", message); }

        /// <summary>409.</summary>
        /// <param name="message">Message.</param>
        /// <returns>Exception.</returns>
        public static OnboardingException Conflict(string message) { return new OnboardingException(409, "Conflict", message); }

        /// <summary>410 (an expired or used link).</summary>
        /// <param name="message">Message.</param>
        /// <returns>Exception.</returns>
        public static OnboardingException Gone(string message) { return new OnboardingException(410, "Gone", message); }

        /// <summary>402.</summary>
        /// <param name="message">Message.</param>
        /// <returns>Exception.</returns>
        public static OnboardingException PaymentRequired(string message) { return new OnboardingException(402, "PaymentRequired", message); }

        /// <summary>429 with Retry-After.</summary>
        /// <param name="retryAfterSeconds">Seconds.</param>
        /// <returns>Exception.</returns>
        public static OnboardingException TooMany(int retryAfterSeconds)
        {
            return new OnboardingException(429, "SlowDown", "Too many attempts; try again in " + retryAfterSeconds + " seconds.") { RetryAfterSeconds = retryAfterSeconds };
        }

        /// <summary>502 or 503 for an Admiral failure.</summary>
        /// <param name="message">Message.</param>
        /// <param name="inner">Inner exception.</param>
        /// <returns>Exception.</returns>
        public static OnboardingException Upstream(string message, Exception? inner = null) { return new OnboardingException(502, "BadGateway", message, inner); }
    }
}
