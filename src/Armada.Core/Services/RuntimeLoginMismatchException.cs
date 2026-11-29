namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Raised when a captain cannot run as a runtime login: the login does not exist in the captain's tenant, it
    /// authenticates a different runtime, or it lives on a different host than the captain's launch host. Also raised
    /// when a login edit or a replacement login on delete would leave bound captains mismatched. It is an
    /// <see cref="ArgumentException"/>, so REST maps it to 400 and MCP to an invalid argument; <see cref="Reason"/> says
    /// which rule failed.
    /// </summary>
    public class RuntimeLoginMismatchException : ArgumentException
    {
        #region Public-Members

        /// <summary>
        /// Stable machine-readable code for this error.
        /// </summary>
        public const string ErrorCode = "RuntimeLoginMismatch";

        /// <summary>
        /// Which rule failed.
        /// </summary>
        public RuntimeLoginMismatchReasonEnum Reason { get; }

        /// <summary>
        /// Login (rlg_ prefix) that did not match.
        /// </summary>
        public string LoginId { get; }

        /// <summary>
        /// Captain (cpt_ prefix) that would have run as the login, or null when the mismatch is about a login edit.
        /// </summary>
        public string? CaptainId { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="reason">Which rule failed.</param>
        /// <param name="loginId">Login that did not match.</param>
        /// <param name="captainId">Captain, or null.</param>
        /// <param name="message">Operator-facing message naming the login, the captain and what differs.</param>
        public RuntimeLoginMismatchException(RuntimeLoginMismatchReasonEnum reason, string loginId, string? captainId, string message)
            : base(message, "LoginId")
        {
            Reason = reason;
            LoginId = loginId ?? String.Empty;
            CaptainId = captainId;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The <c>Data</c> of the 400 answered for this mismatch on every REST route: <see cref="ErrorCode"/>, the login
        /// and the reason.
        /// </summary>
        /// <returns>The error detail.</returns>
        public RuntimeLoginErrorDetail ToErrorDetail()
        {
            return new RuntimeLoginErrorDetail { Code = ErrorCode, LoginId = LoginId, Reason = Reason.ToString() };
        }

        #endregion
    }
}
