namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// Receives what a login's host observed about a runtime login (renewal outcome, sign-in expiry) so it can be kept on
    /// the login's record. The Admiral calls it after a usage capture that carried a renewal report. Implementations apply
    /// the report with <see cref="RuntimeLoginRenewalApplier.Apply"/> and persist the login; the default is
    /// <see cref="NullRuntimeLoginObservationSink"/>. Implementations must be thread safe.
    /// </summary>
    public interface IRuntimeLoginObservationSink
    {
        /// <summary>
        /// Record one renewal report for a login.
        /// </summary>
        /// <param name="tenantId">Owning tenant.</param>
        /// <param name="loginId">Runtime login identifier (rlg_ prefix).</param>
        /// <param name="report">The host's report.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="System.ArgumentNullException">loginId is null or empty, or report is null.</exception>
        Task RecordRenewalAsync(string tenantId, string loginId, RuntimeLoginRenewalReport report, CancellationToken token = default);
    }
}
