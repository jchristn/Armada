namespace Armada.Onboarding.Admiral
{
    using System;

    /// <summary>
    /// An Admiral call failed. <see cref="StatusCode"/> is the HTTP status, or 0 when the Admiral was not reached.
    /// </summary>
    public class AdmiralGatewayException : Exception
    {
        /// <summary>
        /// HTTP status from the Admiral, or 0 when it was not reached.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="statusCode">HTTP status, or 0.</param>
        /// <param name="message">Message (from the Admiral's error body when present).</param>
        /// <param name="inner">Inner exception.</param>
        public AdmiralGatewayException(int statusCode, string message, Exception? inner = null)
            : base(String.IsNullOrEmpty(message) ? "Admiral request failed" : message, inner)
        {
            StatusCode = statusCode;
        }
    }
}
