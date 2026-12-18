namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// How a request to reveal a secret ended: the value, or why not (AG-4.2).
    /// </summary>
    public sealed class SecretRevealResult
    {
        /// <summary>
        /// HTTP status of the answer.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// The value, when it was revealed.
        /// </summary>
        public RevealedSecret? Value { get; }

        /// <summary>
        /// The recorded reveal, when it was revealed.
        /// </summary>
        public Reveal? Record { get; }

        /// <summary>
        /// A refusal with a registered code, or null.
        /// </summary>
        public ActRefusal? Refusal { get; }

        /// <summary>
        /// A plain error (bad request, not found, failure), or null.
        /// </summary>
        public string? Message { get; }

        private SecretRevealResult(int statusCode, RevealedSecret? value, Reveal? record, ActRefusal? refusal, string? message)
        {
            StatusCode = statusCode;
            Value = value;
            Record = record;
            Refusal = refusal;
            Message = message;
        }

        /// <summary>
        /// The value was revealed.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <param name="record">Recorded reveal.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static SecretRevealResult Revealed(RevealedSecret value, Reveal record)
        {
            return new SecretRevealResult(200, value ?? throw new ArgumentNullException(nameof(value)), record ?? throw new ArgumentNullException(nameof(record)), null, null);
        }

        /// <summary>
        /// Refused with a registered code.
        /// </summary>
        /// <param name="statusCode">HTTP status.</param>
        /// <param name="refusal">Refusal.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">The refusal is null.</exception>
        public static SecretRevealResult Refused(int statusCode, ActRefusal refusal)
        {
            return new SecretRevealResult(statusCode, null, null, refusal ?? throw new ArgumentNullException(nameof(refusal)), null);
        }

        /// <summary>
        /// A plain error.
        /// </summary>
        /// <param name="statusCode">HTTP status.</param>
        /// <param name="message">Message.</param>
        /// <returns>The result.</returns>
        public static SecretRevealResult Error(int statusCode, string message)
        {
            return new SecretRevealResult(statusCode, null, null, null, message);
        }
    }
}
