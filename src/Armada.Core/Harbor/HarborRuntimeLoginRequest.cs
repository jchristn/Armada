namespace Armada.Core.Harbor
{
    using Armada.Core.Enums;

    /// <summary>
    /// Base of the server-to-Harbor runtime login requests (probe, discover, sign-in, import), added in 1.6.0 additively
    /// (protocol 1.0) and sent only to a Harbor that advertises <see cref="HarborCapabilityFlags.RuntimeLogins"/>. Each
    /// request is answered by its matching <see cref="HarborRuntimeLoginReply"/>. No request carries a token or a key.
    /// </summary>
    public abstract class HarborRuntimeLoginRequest : HarborMessage
    {
        #region Public-Members

        /// <summary>
        /// Request identifier the reply answers.
        /// </summary>
        public string RequestId { get; set; } = string.Empty;

        /// <summary>
        /// The runtime login (rlg_ prefix), or null for an operation that is not about one login (discovery).
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// The login's harness runtime.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        #endregion

        #region Public-Methods

        /// <summary>
        /// A reply of the matching type carrying this request's identifiers, not yet successful.
        /// </summary>
        /// <returns>The reply.</returns>
        public abstract HarborRuntimeLoginReply CreateReply();

        /// <summary>
        /// A description for logs: the message type, request and login, never a credential.
        /// </summary>
        /// <returns>The description.</returns>
        public override string ToString()
        {
            return GetType().Name + " " + RequestId + (LoginId != null ? " for " + LoginId : "") + " (" + Runtime + ")";
        }

        #endregion
    }
}
