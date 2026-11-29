namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// When a failed launch on a runtime login should re-check that login (UT-01). A vendor CLI whose sign-in was removed
    /// fails each launch ("Please run /login"), and until the next scheduled verification the login still reads SignedIn,
    /// so routing keeps choosing it. A bound captain's exit that is an authentication failure, or that Armada cannot
    /// explain (the CLI's sign-in error carries no status or error type Armada maps), probes the login immediately; a
    /// login found SignedOut or Expired returns the mission to routing instead of resuming or failing it. Decided from the
    /// typed failure kind and the login status only, never from output text. Thread safe.
    /// </summary>
    public static class RuntimeLoginLaunchFailure
    {
        #region Public-Methods

        /// <summary>
        /// Whether a failed exit of this captain should verify its runtime login now.
        /// </summary>
        /// <param name="captain">The captain whose process exited.</param>
        /// <param name="kind">The classified failure kind.</param>
        /// <returns>True for a captain bound to a login whose exit is an auth failure or unclassified.</returns>
        /// <exception cref="ArgumentNullException">captain is null.</exception>
        public static bool ShouldVerify(Captain captain, RuntimeFailureKindEnum kind)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (String.IsNullOrEmpty(captain.LoginId)) return false;
            return kind == RuntimeFailureKindEnum.AuthFailure || kind == RuntimeFailureKindEnum.Unclassified;
        }

        /// <summary>
        /// Whether a verified status means the login cannot run work until someone signs it in again.
        /// </summary>
        /// <param name="status">Login status after the probe.</param>
        /// <returns>True for SignedOut and Expired.</returns>
        public static bool IsSignedOut(RuntimeLoginStatusEnum status)
        {
            return status == RuntimeLoginStatusEnum.SignedOut || status == RuntimeLoginStatusEnum.Expired;
        }

        #endregion
    }
}
