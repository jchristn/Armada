namespace Armada.Runtimes.Logins
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a probe observed about a login: status, operator-facing detail and the account identity the harness reported.
    /// Never a token, a key or raw CLI output. Not thread safe.
    /// </summary>
    public sealed class RuntimeLoginProbeResult
    {
        #region Public-Members

        /// <summary>
        /// Observed status.
        /// </summary>
        public RuntimeLoginStatusEnum Status { get; set; } = RuntimeLoginStatusEnum.Unverified;

        /// <summary>
        /// Operator-facing detail, or null.
        /// </summary>
        public string? StatusDetail { get; set; } = null;

        /// <summary>
        /// Account email, or null when the harness does not report one.
        /// </summary>
        public string? AccountEmail { get; set; } = null;

        /// <summary>
        /// Account organization, or null.
        /// </summary>
        public string? AccountOrganization { get; set; } = null;

        /// <summary>
        /// Plan (for example a subscription tier), or null.
        /// </summary>
        public string? AccountPlan { get; set; } = null;

        /// <summary>
        /// When the sign-in expires, if the harness reports it.
        /// </summary>
        public DateTime? LoginExpiresUtc { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// A result with a status and detail.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <param name="detail">Detail, or null.</param>
        /// <returns>The result.</returns>
        public static RuntimeLoginProbeResult Of(RuntimeLoginStatusEnum status, string? detail)
        {
            return new RuntimeLoginProbeResult { Status = status, StatusDetail = detail };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The observation to record on the login.
        /// </summary>
        /// <param name="platform">The host's operating system.</param>
        /// <returns>The observation.</returns>
        public RuntimeLoginObservation ToObservation(HostPlatformEnum platform)
        {
            return new RuntimeLoginObservation
            {
                Status = Status,
                StatusDetail = StatusDetail,
                AccountEmail = AccountEmail,
                AccountOrganization = AccountOrganization,
                AccountPlan = AccountPlan,
                LoginExpiresUtc = LoginExpiresUtc,
                HostPlatform = platform
            };
        }

        #endregion
    }
}
