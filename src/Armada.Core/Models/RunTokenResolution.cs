namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Answer to a presented run token: who is calling, or why the token is refused.
    /// </summary>
    public sealed class RunTokenResolution
    {
        /// <summary>Code of a token whose run is over, or that was revoked or expired.</summary>
        public const string RunEndedCode = "RunEnded";

        /// <summary>Code of a token whose run a freeze has stopped.</summary>
        public const string FrozenCode = "Frozen";

        /// <summary>The caller, or null when the token is refused.</summary>
        public AuthContext? Caller { get; private init; } = null;

        /// <summary>Error code of the refusal, or null. A value that was never a run token of this server has none.</summary>
        public string? Code { get; private init; } = null;

        /// <summary>The refusal in one sentence.</summary>
        public string Message { get; private init; } = String.Empty;

        /// <summary>
        /// The token is good.
        /// </summary>
        /// <param name="caller">Who is calling.</param>
        /// <returns>The resolution.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public static RunTokenResolution For(AuthContext caller)
        {
            return new RunTokenResolution { Caller = caller ?? throw new ArgumentNullException(nameof(caller)) };
        }

        /// <summary>
        /// The token is refused.
        /// </summary>
        /// <param name="code">Error code, or null.</param>
        /// <param name="message">The refusal in one sentence.</param>
        /// <returns>The resolution.</returns>
        public static RunTokenResolution Refuse(string? code, string message)
        {
            return new RunTokenResolution { Code = code, Message = message };
        }
    }
}
