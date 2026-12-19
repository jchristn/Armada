namespace Armada.Server.A2A
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Who an A2A request comes from: the Admiral's own view of the caller, and whether it is a person or a peer.
    /// </summary>
    public sealed class A2ACaller
    {
        #region Public-Members

        /// <summary>
        /// The caller as the Admiral authenticated it.
        /// </summary>
        public AuthContext Auth { get; }

        /// <summary>
        /// A person or a peer.
        /// </summary>
        public AgentTaskCallerKindEnum Kind { get; }

        /// <summary>
        /// The principal the protocol scopes tasks by: user:{id} for a person, peer:{id} for a peer.
        /// </summary>
        public string Principal { get; }

        /// <summary>
        /// True for the Admiral itself, bringing a task its caller is not following up to date (see A2AResumer).
        /// </summary>
        public bool IsResume { get; init; } = false;

        /// <summary>
        /// Why Armada refused this request, or null. Voltaic does not carry it over HTTP+JSON, so the host adds it.
        /// </summary>
        public A2AErrorInfo? Refusal { get; internal set; } = null;

        /// <summary>
        /// True when the request reads webhook configurations: it gets them without their token and credentials, which only a
        /// delivery reads.
        /// </summary>
        public bool ReadsPushConfigs { get; internal set; } = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="auth">The caller as the Admiral authenticated it.</param>
        /// <param name="kind">A person or a peer.</param>
        /// <param name="principal">The principal the protocol scopes tasks by.</param>
        /// <exception cref="ArgumentNullException">Thrown when auth or principal is null.</exception>
        public A2ACaller(AuthContext auth, AgentTaskCallerKindEnum kind, string principal)
        {
            Auth = auth ?? throw new ArgumentNullException(nameof(auth));
            Kind = kind;
            Principal = String.IsNullOrEmpty(principal) ? throw new ArgumentNullException(nameof(principal)) : principal;
        }

        #endregion
    }
}
