namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;

    /// <summary>Observation sink that records every renewal report it receives. Thread safe.</summary>
    public sealed class RecordingLoginObservationSink : IRuntimeLoginObservationSink
    {
        /// <summary>Recorded reports as "loginId:outcome".</summary>
        public List<string> Reports
        {
            get { lock (_Lock) return new List<string>(_Reports); }
        }

        private readonly object _Lock = new object();
        private readonly List<string> _Reports = new List<string>();

        /// <inheritdoc />
        public Task RecordRenewalAsync(string tenantId, string loginId, RuntimeLoginRenewalReport report, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            if (report == null) throw new ArgumentNullException(nameof(report));
            lock (_Lock) _Reports.Add(loginId + ":" + report.Outcome);
            return Task.CompletedTask;
        }
    }
}
