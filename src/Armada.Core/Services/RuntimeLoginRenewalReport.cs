namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What the login's host observed when it checked whether an idle subscription sign-in needed renewal. Produced on the
    /// login's host and carried back to the Admiral inside a <see cref="UsageProbeResult"/>; it never holds token material,
    /// only the outcome and times. Not thread safe.
    /// </summary>
    public class RuntimeLoginRenewalReport
    {
        #region Public-Members

        /// <summary>
        /// Renewal outcome. Default <see cref="RuntimeLoginRenewalOutcomeEnum.NotNeeded"/>.
        /// </summary>
        public RuntimeLoginRenewalOutcomeEnum Outcome { get; set; } = RuntimeLoginRenewalOutcomeEnum.NotNeeded;

        /// <summary>
        /// When the host made the check (UTC).
        /// </summary>
        public DateTime AttemptedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Access-token expiry of the freshest saved sign-in after the check (UTC), or null when unknown.
        /// </summary>
        public DateTime? LoginExpiresUtc { get; set; } = null;

        /// <summary>
        /// Whether the check made a renewal request (Renewed, Rejected or Failed after a request); false for NotNeeded and
        /// InUse.
        /// </summary>
        public bool Attempted =>
            Outcome == RuntimeLoginRenewalOutcomeEnum.Renewed
            || Outcome == RuntimeLoginRenewalOutcomeEnum.Rejected
            || Outcome == RuntimeLoginRenewalOutcomeEnum.Failed;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public RuntimeLoginRenewalReport()
        {
        }

        /// <summary>
        /// Create a report.
        /// </summary>
        /// <param name="outcome">Outcome.</param>
        /// <param name="attemptedUtc">When the check ran (UTC).</param>
        /// <param name="loginExpiresUtc">Access-token expiry after the check, or null.</param>
        /// <returns>The report.</returns>
        public static RuntimeLoginRenewalReport Create(RuntimeLoginRenewalOutcomeEnum outcome, DateTime attemptedUtc, DateTime? loginExpiresUtc)
        {
            return new RuntimeLoginRenewalReport { Outcome = outcome, AttemptedUtc = attemptedUtc, LoginExpiresUtc = loginExpiresUtc };
        }

        #endregion
    }
}
