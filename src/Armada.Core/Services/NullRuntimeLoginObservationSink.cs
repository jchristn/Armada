namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Observation sink that keeps nothing. Used until runtime logins are persisted. Thread safe.
    /// </summary>
    public class NullRuntimeLoginObservationSink : IRuntimeLoginObservationSink
    {
        /// <summary>
        /// Shared instance.
        /// </summary>
        public static NullRuntimeLoginObservationSink Instance { get; } = new NullRuntimeLoginObservationSink();

        /// <inheritdoc />
        public Task RecordRenewalAsync(string tenantId, string loginId, RuntimeLoginRenewalReport report, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            if (report == null) throw new ArgumentNullException(nameof(report));
            return Task.CompletedTask;
        }
    }
}
