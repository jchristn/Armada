namespace Armada.Core.Models
{
    /// <summary>
    /// Whether a peer may send a task to an employee now (AG-4.12, AG-4.20).
    /// </summary>
    public class PeerAdmission
    {
        /// <summary>
        /// Whether it may.
        /// </summary>
        public bool Allowed { get; set; } = false;

        /// <summary>
        /// The code of a refusal: Forbidden when the employee or duty is outside the peer's scope, SlowDown at a rate.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// Why, for the peer.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// Seconds to wait before another task counts, at a rate.
        /// </summary>
        public int? RetryAfterSeconds { get; set; } = null;

        /// <summary>
        /// Allowed.
        /// </summary>
        /// <returns>The admission.</returns>
        public static PeerAdmission Allow()
        {
            return new PeerAdmission { Allowed = true };
        }

        /// <summary>
        /// Refused.
        /// </summary>
        /// <param name="code">Code.</param>
        /// <param name="message">Why.</param>
        /// <param name="retryAfterSeconds">Seconds to wait, or null.</param>
        /// <returns>The admission.</returns>
        public static PeerAdmission Refuse(string code, string message, int? retryAfterSeconds = null)
        {
            return new PeerAdmission { Allowed = false, Code = code, Message = message, RetryAfterSeconds = retryAfterSeconds };
        }
    }
}
