namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The usage capture loop's sink for idle-renewal reports: each report is applied to its login and saved through
    /// <see cref="RuntimeLoginService.RecordRenewalAsync"/>, which raises <c>login.changed</c> and, on the configured
    /// number of failures in a row, a <c>login.renewal_failed</c> notification. Thread safe.
    /// </summary>
    public sealed class RuntimeLoginRenewalRecorder : IRuntimeLoginObservationSink
    {
        #region Private-Members

        private readonly RuntimeLoginService _Logins;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logins">Runtime login service.</param>
        /// <exception cref="ArgumentNullException">logins is null.</exception>
        public RuntimeLoginRenewalRecorder(RuntimeLoginService logins)
        {
            _Logins = logins ?? throw new ArgumentNullException(nameof(logins));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Record one renewal report.
        /// </summary>
        /// <param name="tenantId">Tenant of the login (empty for an untenanted deployment).</param>
        /// <param name="loginId">Login.</param>
        /// <param name="report">The host's report.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArgumentNullException">loginId or report is null.</exception>
        public async Task RecordRenewalAsync(string tenantId, string loginId, RuntimeLoginRenewalReport report, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentNullException(nameof(loginId));
            if (report == null) throw new ArgumentNullException(nameof(report));
            await _Logins.RecordRenewalAsync(tenantId, loginId, report, token).ConfigureAwait(false);
        }

        #endregion
    }
}
