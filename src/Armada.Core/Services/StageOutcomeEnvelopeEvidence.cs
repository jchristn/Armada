namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Routing;

    /// <summary>
    /// The attempts a measured envelope reads (AG-6.1): the same judged stage outcomes as the first-pass rate (AG-6.5).
    /// </summary>
    public class StageOutcomeEnvelopeEvidence : IEnvelopeEvidence
    {
        private readonly FirstPassRateService _Rates;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public StageOutcomeEnvelopeEvidence(DatabaseDriver database)
        {
            _Rates = new FirstPassRateService(database);
        }

        /// <inheritdoc />
        public Task<List<EnvelopeAttempt>> ReadAttemptsAsync(string tenantId, string employeeId, int limit, CancellationToken token = default)
        {
            return _Rates.ReadAttemptsAsync(tenantId, employeeId, limit, token);
        }
    }
}
