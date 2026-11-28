namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Raised when a runtime login that still has bound captains is deleted without naming a replacement login or asking
    /// to unbind them. It is an <see cref="InvalidOperationException"/> (a state conflict); REST maps it to 409.
    /// </summary>
    public class RuntimeLoginInUseException : InvalidOperationException
    {
        #region Public-Members

        /// <summary>
        /// Stable machine-readable code for this error.
        /// </summary>
        public const string ErrorCode = "RuntimeLoginInUse";

        /// <summary>
        /// Login (rlg_ prefix) that is still in use.
        /// </summary>
        public string LoginId { get; }

        /// <summary>
        /// Captains (cpt_ prefix) bound to the login.
        /// </summary>
        public IReadOnlyList<string> CaptainIds { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="loginId">Login still in use.</param>
        /// <param name="captainIds">Bound captains.</param>
        public RuntimeLoginInUseException(string loginId, IReadOnlyList<string> captainIds)
            : base("Runtime login " + loginId + " is used by " + (captainIds?.Count ?? 0) + " captain(s). Name a replacement login or set unbind=true to delete it.")
        {
            LoginId = loginId ?? String.Empty;
            CaptainIds = captainIds ?? new List<string>();
        }

        #endregion
    }
}
