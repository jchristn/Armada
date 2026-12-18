namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// How a change to a token's reveal scope ended.
    /// </summary>
    public sealed class RevealScopeChange
    {
        /// <summary>
        /// HTTP status of the answer.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// The scope after the change, or null.
        /// </summary>
        public RevealScope? Scope { get; }

        /// <summary>
        /// A refusal with a registered code, or null.
        /// </summary>
        public ActRefusal? Refusal { get; }

        /// <summary>
        /// A plain error, or null.
        /// </summary>
        public string? Message { get; }

        private RevealScopeChange(int statusCode, RevealScope? scope, ActRefusal? refusal, string? message)
        {
            StatusCode = statusCode;
            Scope = scope;
            Refusal = refusal;
            Message = message;
        }

        /// <summary>
        /// The scope was set.
        /// </summary>
        /// <param name="scope">The scope.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">The scope is null.</exception>
        public static RevealScopeChange Changed(RevealScope scope)
        {
            return new RevealScopeChange(200, scope ?? throw new ArgumentNullException(nameof(scope)), null, null);
        }

        /// <summary>
        /// Refused with a registered code.
        /// </summary>
        /// <param name="refusal">Refusal.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">The refusal is null.</exception>
        public static RevealScopeChange Refused(ActRefusal refusal)
        {
            return new RevealScopeChange(403, null, refusal ?? throw new ArgumentNullException(nameof(refusal)), null);
        }

        /// <summary>
        /// A plain error.
        /// </summary>
        /// <param name="statusCode">HTTP status.</param>
        /// <param name="message">Message.</param>
        /// <returns>The result.</returns>
        public static RevealScopeChange Error(int statusCode, string message)
        {
            return new RevealScopeChange(statusCode, null, null, message);
        }
    }
}
