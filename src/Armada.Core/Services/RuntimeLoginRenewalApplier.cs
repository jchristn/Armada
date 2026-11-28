namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Applies a host's renewal report to a runtime login record: last attempt time and outcome, last successful renewal,
    /// the reported sign-in expiry, the consecutive failure streak, and <see cref="RuntimeLoginStatusEnum.SignedOut"/> when the
    /// provider rejected the refresh token. Pure: mutates only the given login. Thread safe for distinct logins.
    /// </summary>
    public static class RuntimeLoginRenewalApplier
    {
        #region Public-Members

        /// <summary>
        /// Status detail set when the provider rejects the saved sign-in.
        /// </summary>
        public static string SignInAgainDetail { get; set; } = "The provider no longer accepts this sign-in. Sign in again.";

        /// <summary>
        /// Consecutive failures at which <see cref="Apply"/> asks the caller to notify the operator. Default 2, minimum 1.
        /// </summary>
        public static int NotifyAfterFailures
        {
            get => _NotifyAfterFailures;
            set => _NotifyAfterFailures = value < 1 ? 1 : value;
        }

        #endregion

        #region Private-Members

        private static int _NotifyAfterFailures = 2;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Apply a report to a login.
        /// </summary>
        /// <param name="login">The login record to update.</param>
        /// <param name="report">The host's report.</param>
        /// <returns>True when the failure streak just reached <see cref="NotifyAfterFailures"/>, so the caller should notify.</returns>
        /// <exception cref="ArgumentNullException">login or report is null.</exception>
        public static bool Apply(RuntimeLogin login, RuntimeLoginRenewalReport report)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            if (report == null) throw new ArgumentNullException(nameof(report));
            if (report.LoginExpiresUtc.HasValue) login.LoginExpiresUtc = report.LoginExpiresUtc;
            if (!report.Attempted) return false;

            login.LastRenewalAttemptUtc = report.AttemptedUtc;
            login.LastRenewalOutcome = report.Outcome;
            login.LastUpdateUtc = DateTime.UtcNow;
            switch (report.Outcome)
            {
                case RuntimeLoginRenewalOutcomeEnum.Renewed:
                    login.LastRenewedUtc = report.AttemptedUtc;
                    login.RenewalFailureStreak = 0;
                    if (login.Status == RuntimeLoginStatusEnum.Expired) login.Status = RuntimeLoginStatusEnum.SignedIn;
                    return false;
                case RuntimeLoginRenewalOutcomeEnum.Rejected:
                    login.Status = RuntimeLoginStatusEnum.SignedOut;
                    login.StatusDetail = SignInAgainDetail;
                    break;
            }

            login.RenewalFailureStreak = login.RenewalFailureStreak + 1;
            return login.RenewalFailureStreak == NotifyAfterFailures;
        }

        #endregion
    }
}
