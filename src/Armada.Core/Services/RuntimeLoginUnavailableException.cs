namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Raised when a captain bound to a runtime login cannot launch with it: the login directory or API key is missing on
    /// its host, the login is for another runtime or host, or the target Harbor cannot apply logins. The launch fails
    /// instead of silently falling back to the host default login. Classified as
    /// <see cref="RuntimeFailureKindEnum.RuntimeLoginUnavailable"/> (captain unavailable).
    /// </summary>
    public class RuntimeLoginUnavailableException : InvalidOperationException
    {
        #region Public-Members

        /// <summary>
        /// The login that could not be used (rlg_ prefix), or null when unknown.
        /// </summary>
        public string? LoginId { get; }

        /// <summary>
        /// The captain's runtime.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; }

        /// <summary>
        /// Failure classification, always <see cref="RuntimeFailureKindEnum.RuntimeLoginUnavailable"/>.
        /// </summary>
        public RuntimeFailureKindEnum FailureKind => RuntimeFailureKindEnum.RuntimeLoginUnavailable;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runtime">The captain's runtime.</param>
        /// <param name="loginId">The login, or null.</param>
        /// <param name="message">Operator-facing reason, without secrets.</param>
        /// <param name="inner">The underlying failure, or null.</param>
        public RuntimeLoginUnavailableException(AgentRuntimeEnum runtime, string? loginId, string message, Exception? inner = null)
            : base(String.IsNullOrWhiteSpace(message) ? "The runtime login is unavailable." : message, inner)
        {
            Runtime = runtime;
            LoginId = String.IsNullOrWhiteSpace(loginId) ? null : loginId;
        }

        #endregion
    }
}
